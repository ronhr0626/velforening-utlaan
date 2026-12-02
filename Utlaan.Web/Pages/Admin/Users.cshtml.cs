using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Lists all users with status and role, and lets admins approve, deactivate, activate and delete them
public class UsersModel(UserManager<IdentityUser> userManager, RetentionService retention) : PageModel
{
    public record UserRow(string Id, string FullName, string Email, string Status, string Role);

    public List<UserRow> Users { get; private set; } = [];

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync()
    {
        var users = await userManager.Users.OrderBy(u => u.Email).ToListAsync();

        foreach (var user in users)
        {
            var claims = await userManager.GetClaimsAsync(user);
            var fullName = claims.FirstOrDefault(c => c.Type == UserClaims.FullName)?.Value ?? "";
            var approved = claims.Any(c => c.Type == UserClaims.ApprovedAt);
            var locked = user.LockoutEnd > DateTimeOffset.UtcNow;

            // Locked and never approved = waiting; locked after approval = deactivated
            var status = !locked ? "Aktiv" : approved ? "Deaktivert" : "Venter";

            var role = await userManager.IsInRoleAsync(user, Roles.SuperAdmin) ? "SuperAdmin"
                     : await userManager.IsInRoleAsync(user, Roles.Admin) ? "Admin"
                     : "Bruker";

            Users.Add(new UserRow(user.Id, fullName, user.Email ?? "", status, role));
        }
    }

    public async Task<IActionResult> OnPostApproveAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        var claims = await userManager.GetClaimsAsync(user);
        if (!claims.Any(c => c.Type == UserClaims.ApprovedAt))
            await userManager.AddClaimAsync(user, new Claim(UserClaims.ApprovedAt, DateTime.UtcNow.ToString("o")));

        await userManager.SetLockoutEndDateAsync(user, null);
        Message = $"{user.Email} er godkjent.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeactivateAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        // Nobody can deactivate themselves
        if (user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier))
        {
            Message = "Du kan ikke deaktivere deg selv.";
            return RedirectToPage();
        }

        // Only a SuperAdmin can deactivate a SuperAdmin
        if (await userManager.IsInRoleAsync(user, Roles.SuperAdmin) && !User.IsInRole(Roles.SuperAdmin))
            return Forbid();

        // Mark as approved so the status shows "Deaktivert" and not "Venter"
        var claims = await userManager.GetClaimsAsync(user);
        if (!claims.Any(c => c.Type == UserClaims.ApprovedAt))
            await userManager.AddClaimAsync(user, new Claim(UserClaims.ApprovedAt, DateTime.UtcNow.ToString("o")));

        // Older accounts may have lockout disabled; it must be on for the block to work
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        // Invalidate existing login cookies so the user is logged out
        await userManager.UpdateSecurityStampAsync(user);

        Message = $"{user.Email} er deaktivert.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostActivateAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        await userManager.SetLockoutEndDateAsync(user, null);
        Message = $"{user.Email} er aktivert igjen.";
        return RedirectToPage();
    }

    // Deletes a member who has left: their name is removed from all loans, then the account is deleted
    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier))
        {
            Message = "Du kan ikke slette deg selv.";
            return RedirectToPage();
        }

        // Only a SuperAdmin can delete a SuperAdmin
        if (await userManager.IsInRoleAsync(user, Roles.SuperAdmin) && !User.IsInRole(Roles.SuperAdmin))
            return Forbid();

        if (await retention.HasActiveLoansAsync(user.Id))
        {
            Message = $"{user.Email} har lån som ikke er levert. Merk dem som levert under Alle lån først.";
            return RedirectToPage();
        }

        var anonymized = await retention.AnonymizeUserLoansAsync(user.Id);
        var result = await userManager.DeleteAsync(user);

        Message = result.Succeeded
            ? $"{user.Email} er slettet. Navnet er fjernet fra {anonymized} lån."
            : "Kunne ikke slette brukeren.";
        return RedirectToPage();
    }
}
