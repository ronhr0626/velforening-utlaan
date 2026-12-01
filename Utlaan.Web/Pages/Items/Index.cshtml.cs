using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Utlaan.Core;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Items;

// Lists all items with status, and lets the user borrow available ones
public class IndexModel(ApplicationDbContext db, LoanService loanService) : PageModel
{
    public record ItemRow(int Id, string Name, string Description, string? BorrowerName, DateTime? DueDate);

    public List<ItemRow> Items { get; private set; } = [];

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync()
    {
        Items = await db.Items
            .OrderBy(i => i.Id)
            .Select(i => new ItemRow(
                i.Id,
                i.Name,
                i.Description,
                db.Loans.Where(l => l.ItemId == i.Id && l.ReturnedAt == null)
                    .Select(l => l.BorrowerName).FirstOrDefault(),
                db.Loans.Where(l => l.ItemId == i.Id && l.ReturnedAt == null)
                    .Select(l => (DateTime?)l.DueDate).FirstOrDefault()))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostBorrowAsync(int itemId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Show the full name to other residents; fall back to email for older accounts
        var fullName = User.FindFirstValue(UserClaims.FullName);
        var borrowerName = string.IsNullOrWhiteSpace(fullName) ? User.Identity!.Name! : fullName;

        try
        {
            var loan = await loanService.BorrowAsync(itemId, userId, borrowerName);
            Message = $"Lånt! Lever innen {loan.DueDate.ToLocalTime():dd.MM.yyyy}.";
        }
        catch (LoanException ex)
        {
            Message = ex.Message;
        }

        return RedirectToPage();
    }
}