using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Utlaan.Core.Models;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Admin settings for anonymizing old loans (on/off and number of months)
public class RetentionModel(RetentionService retention) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public int DueCount { get; private set; }
    public int AnonymizedCount { get; private set; }
    public List<Loan> DueLoans { get; private set; } = [];
    public DateTime? LastRunAt { get; private set; }
    public int LastRunCount { get; private set; }

    [TempData]
    public string? Message { get; set; }

    public class InputModel
    {
        [Display(Name = "Anonymiser automatisk (én gang i døgnet)")]
        public bool AutoAnonymize { get; set; }

        [Range(1, 120, ErrorMessage = "Velg mellom 1 og 120 måneder.")]
        [Display(Name = "Anonymiser leverte lån etter (måneder)")]
        public int RetentionMonths { get; set; } = 12;
    }

    public async Task OnGetAsync()
    {
        var settings = await retention.GetSettingsAsync();
        Input = new InputModel
        {
            AutoAnonymize = settings.AutoAnonymize,
            RetentionMonths = settings.RetentionMonths
        };
        await LoadStatusAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadStatusAsync();
            return Page();
        }

        var settings = await retention.GetSettingsAsync();
        settings.AutoAnonymize = Input.AutoAnonymize;
        settings.RetentionMonths = Input.RetentionMonths;
        await retention.SaveAsync();

        Message = "Innstillingene er lagret.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRunNowAsync()
    {
        var count = await retention.AnonymizeDueAsync();
        Message = count == 0 ? "Ingen lån trengte anonymisering." : $"{count} lån er anonymisert.";
        return RedirectToPage();
    }

    private async Task LoadStatusAsync()
    {
        var settings = await retention.GetSettingsAsync();
        DueLoans = await retention.GetDueLoansAsync();
        DueCount = DueLoans.Count;
        AnonymizedCount = await retention.CountAnonymizedAsync();
        LastRunAt = settings.LastRunAt;
        LastRunCount = settings.LastRunCount;
    }
}
