using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Utlaan.Web.Data;

namespace Utlaan.Web.Areas.Identity.Pages.Account;

// Replaces the default Identity register page: full name, privacy acceptance and admin approval
[AllowAnonymous]
public class RegisterModel(UserManager<IdentityUser> userManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Navn må fylles ut.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Navn må være 2–100 tegn.")]
        [Display(Name = "Fullt navn")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "Ugyldig e-postadresse.")]
        [Display(Name = "E-post")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Passord må fylles ut.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Passord må være minst 6 tegn.")]
        [DataType(DataType.Password)]
        [Display(Name = "Passord")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passordene er ikke like.")]
        [Display(Name = "Gjenta passord")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Set by the buttons on the privacy page; must be true
        [Range(typeof(bool), "true", "true", ErrorMessage = "Du må godta personvernerklæringen.")]
        public bool AcceptPrivacy { get; set; }
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");

        // All fields and the privacy acceptance are validated here
        if (!ModelState.IsValid) return Page();

        var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
        var result = await userManager.CreateAsync(user, Input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        // Store the full name as a claim; it is added to the login cookie automatically
        await userManager.AddClaimAsync(user, new Claim(UserClaims.FullName, Input.FullName.Trim()));

        // Document when the user accepted the privacy policy (UTC, ISO 8601)
        await userManager.AddClaimAsync(user, new Claim(UserClaims.PrivacyAcceptedAt, DateTime.UtcNow.ToString("o")));

        // Admin approval replaces email confirmation: confirm the email automatically
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await userManager.ConfirmEmailAsync(user, token);

        // Lock the account until an admin approves it (no automatic login)
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        return RedirectToPage("/RegisterPending", new { area = "" });
    }
}
