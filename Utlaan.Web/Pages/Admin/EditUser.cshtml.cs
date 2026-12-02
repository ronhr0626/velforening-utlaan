using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Admin: change name, email and confirmation. SuperAdmin: also give/remove the Admin role.
public class EditUserModel(UserManager<IdentityUser> userManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    // Only a SuperAdmin may change the Admin role
    public bool CanChangeAdmin => User.IsInRole(Roles.SuperAdmin);

    public class InputModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Navn må fylles ut.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Navn må være 2–100 tegn.")]
        [Display(Name = "Fullt navn")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "Ugyldig e-postadresse.")]
        [StringLength(256)]
        [Display(Name = "E-post")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "E-post bekreftet")]
        public bool EmailConfirmed { get; set; }

        [Display(Name = "Administrator")]
        public bool IsAdmin { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        // Only a SuperAdmin can edit a SuperAdmin account
        if (await userManager.IsInRoleAsync(user, Roles.SuperAdmin) && !CanChangeAdmin)
            return Forbid();

        var claims = await userManager.GetClaimsAsync(user);

        Input = new InputModel
        {
            Id = user.Id,
            FullName = claims.FirstOrDefault(c => c.Type == UserClaims.FullName)?.Value ?? "",
            Email = user.Email ?? "",
            EmailConfirmed = user.EmailConfirmed,
            IsAdmin = await userManager.IsInRoleAsync(user, Roles.Admin)
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.FindByIdAsync(Input.Id);
        if (user is null) return NotFound();

        var targetIsSuperAdmin = await userManager.IsInRoleAsync(user, Roles.SuperAdmin);
        if (targetIsSuperAdmin && !CanChangeAdmin) return Forbid();

        var wasAdmin = await userManager.IsInRoleAsync(user, Roles.Admin);

        // Plain admins never send the checkbox, so keep the current role
        if (!CanChangeAdmin) Input.IsAdmin = wasAdmin;

        // Validation attributes on InputModel are checked here
        if (!ModelState.IsValid) return Page();

        // A SuperAdmin must always keep the Admin role (also covers removing your own)
        if (targetIsSuperAdmin && !Input.IsAdmin)
        {
            ModelState.AddModelError(string.Empty, "En SuperAdmin må alltid være Admin.");
            return Page();
        }

        // Nobody can remove their own admin role
        var isSelf = user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (isSelf && wasAdmin && !Input.IsAdmin)
        {
            ModelState.AddModelError(string.Empty, "Du kan ikke fjerne din egen admin-rolle.");
            return Page();
        }

        user.Email = Input.Email;
        user.UserName = Input.Email;
        user.EmailConfirmed = Input.EmailConfirmed;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        // Add or replace the full name claim
        var newName = Input.FullName.Trim();
        var claims = await userManager.GetClaimsAsync(user);
        var nameClaim = claims.FirstOrDefault(c => c.Type == UserClaims.FullName);

        if (nameClaim is null)
            await userManager.AddClaimAsync(user, new Claim(UserClaims.FullName, newName));
        else if (nameClaim.Value != newName)
            await userManager.ReplaceClaimAsync(user, nameClaim, new Claim(UserClaims.FullName, newName));

        if (CanChangeAdmin)
        {
            if (Input.IsAdmin && !wasAdmin) await userManager.AddToRoleAsync(user, Roles.Admin);
            if (!Input.IsAdmin && wasAdmin) await userManager.RemoveFromRoleAsync(user, Roles.Admin);
        }

        return RedirectToPage("/Admin/Users");
    }
}
