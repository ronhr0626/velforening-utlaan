using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Utlaan.Web.Areas.Identity.Pages.Account;

// Replaces the default Identity login page with a Norwegian version
[AllowAnonymous]
public class LoginModel(SignInManager<IdentityUser> signInManager, UserManager<IdentityUser> userManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "Ugyldig e-postadresse.")]
        [Display(Name = "E-post")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Passord må fylles ut.")]
        [DataType(DataType.Password)]
        [Display(Name = "Passord")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Husk meg")]
        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        // Clear any leftover external login cookie
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");

        if (!ModelState.IsValid) return Page();

        // Locked accounts (waiting or deactivated): only reveal the status if the password is correct
        var user = await userManager.FindByEmailAsync(Input.Email);
        if (user is not null && await userManager.IsLockedOutAsync(user))
        {
            if (await userManager.CheckPasswordAsync(user, Input.Password))
                return RedirectToPage("./Lockout");

            ModelState.AddModelError(string.Empty, "Feil e-post eller passord.");
            return Page();
        }

        var result = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

        if (result.Succeeded) return LocalRedirect(ReturnUrl);

        // Same message for wrong email and wrong password (does not reveal which accounts exist)
        ModelState.AddModelError(string.Empty, "Feil e-post eller passord.");
        return Page();
    }
}
