using Microsoft.AspNetCore.Identity;
using Utlaan.Core.Models;

namespace Utlaan.Web.Data;

// Inserts starting data once: items, roles and the admin account
public static class DbSeeder
{
    public static void SeedItems(ApplicationDbContext db)
    {
        if (db.Items.Any()) return;

        db.Items.AddRange(
            new Item { Name = "Gressklipper", Description = "Bensindrevet gressklipper" },
            new Item { Name = "Datamaskin", Description = "Bærbar PC" },
            new Item { Name = "Kajakk", Description = "Enmannskajakk med åre og vest" },
            new Item { Name = "Bordtennisbord", Description = "Bordtennisbord med racketer og baller" },
            new Item { Name = "Fotballer med minimål", Description = "4 fotballer og 2 minimål" },
            new Item { Name = "Biljardbord", Description = "Biljardbord med køer og kuler" }
        );
        db.SaveChanges();
    }

    public static async Task SeedRolesAndAdminAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // Create roles if missing
        foreach (var role in new[] { Roles.User, Roles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Admin credentials come from appsettings.Development.json
        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
            await userManager.AddToRoleAsync(admin, Roles.Admin);
    }
}