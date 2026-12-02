using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Utlaan.Core.Models;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Lets an admin see all items and add new ones
public class ItemsModel(ApplicationDbContext db) : PageModel
{
    public List<Item> Items { get; private set; } = [];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Navn må fylles ut.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Navn må være 2–100 tegn.")]
        [Display(Name = "Navn")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Beskrivelse kan være maks 500 tegn.")]
        [Display(Name = "Beskrivelse")]
        public string? Description { get; set; }

        // Empty means no due date
        [Range(1, 365, ErrorMessage = "Låneperiode må være mellom 1 og 365 dager.")]
        [Display(Name = "Låneperiode (dager, tom = ingen frist)")]
        public int? LoanPeriodDays { get; set; }
    }

    public async Task OnGetAsync()
    {
        Items = await db.Items.OrderBy(i => i.Id).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            Items = await db.Items.OrderBy(i => i.Id).ToListAsync();
            return Page();
        }

        db.Items.Add(new Item
        {
            Name = Input.Name.Trim(),
            Description = Input.Description?.Trim() ?? string.Empty,
            LoanPeriodDays = Input.LoanPeriodDays
        });
        await db.SaveChangesAsync();

        Message = $"{Input.Name.Trim()} er lagt til.";
        return RedirectToPage();
    }
}
