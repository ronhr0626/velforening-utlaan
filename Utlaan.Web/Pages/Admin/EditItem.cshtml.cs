using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Lets an admin change an item's name, description and loan period
public class EditItemModel(ApplicationDbContext db) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int Id { get; set; }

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

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var item = await db.Items.FindAsync(id);
        if (item is null) return NotFound();

        Input = new InputModel
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            LoanPeriodDays = item.LoanPeriodDays
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var item = await db.Items.FindAsync(Input.Id);
        if (item is null) return NotFound();

        item.Name = Input.Name.Trim();
        item.Description = Input.Description?.Trim() ?? string.Empty;

        // Only affects new loans; existing loans keep their due date
        item.LoanPeriodDays = Input.LoanPeriodDays;

        await db.SaveChangesAsync();
        return RedirectToPage("/Admin/Items");
    }
}
