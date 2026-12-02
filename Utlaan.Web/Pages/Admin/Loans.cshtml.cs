using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Utlaan.Core;
using Utlaan.Core.Models;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Lets an admin see all loans and mark active ones as returned
public class LoansModel(ApplicationDbContext db, LoanService loanService) : PageModel
{
    public List<Loan> Loans { get; private set; } = [];

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync()
    {
        // Active loans first, then history, newest first
        Loans = await db.Loans
            .Include(l => l.Item)
            .OrderBy(l => l.ReturnedAt != null)
            .ThenByDescending(l => l.LoanDate)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostReturnAsync(int loanId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        try
        {
            await loanService.ReturnAsync(loanId, adminId, isAdmin: true);
            Message = "Lånet er merket som levert.";
        }
        catch (LoanException ex)
        {
            Message = ex.Message;
        }

        return RedirectToPage();
    }
}
