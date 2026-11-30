using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Lists all users with confirmation status and highest role
public class UsersModel(UserManager<IdentityUser> userManager) : PageModel
{
    public record UserRow(string Id, string Email, bool EmailConfirmed, string Role);

    public List<UserRow> Users { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var users = await userManager.Users.OrderBy(u => u.Email).ToListAsync();

        foreach (var user in users)
        {
            var role = await userManager.IsInRoleAsync(user, Roles.SuperAdmin) ? "SuperAdmin"
                     : await userManager.IsInRoleAsync(user, Roles.Admin) ? "Admin"
                     : "Bruker";

            Users.Add(new UserRow(user.Id, user.Email ?? "", user.EmailConfirmed, role));
        }
    }
}