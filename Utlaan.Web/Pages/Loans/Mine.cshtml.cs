using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Utlaan.Core;
using Utlaan.Core.Models;

namespace Utlaan.Web.Pages.Loans;

// Shows the current user's active loans and lets them return items
public class MineModel(LoanService loanService) : PageModel
{
    public List<Loan> Loans { get; private set; } = [];

    [TempData]
    public string? Message { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task OnGetAsync()
    {
        Loans = await loanService.GetMyActiveLoansAsync(UserId);
    }

    public async Task<IActionResult> OnPostReturnAsync(int loanId)
    {
        try
        {
            await loanService.ReturnAsync(loanId, UserId);
            Message = "Levert. Takk!";
        }
        catch (LoanException ex)
        {
            Message = ex.Message;
        }

        return RedirectToPage();
    }
}
