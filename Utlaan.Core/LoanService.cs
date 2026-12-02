using Utlaan.Core.Models;

namespace Utlaan.Core;

// Thrown when a loan rule is broken
public class LoanException(string message) : Exception(message);

// All lending rules live here
public class LoanService(ILoanRepository repo, TimeProvider clock)
{
    public async Task<Loan> BorrowAsync(int itemId, string userId, string borrowerName)
    {
        var item = await repo.GetItemAsync(itemId)
            ?? throw new LoanException("Gjenstanden finnes ikke.");

        // An item cannot be borrowed by two users at the same time
        if (await repo.GetActiveLoanForItemAsync(itemId) is not null)
            throw new LoanException($"{item.Name} er allerede utlånt.");

        var now = clock.GetUtcNow().UtcDateTime;
        var loan = new Loan
        {
            ItemId = itemId,
            UserId = userId,
            BorrowerName = borrowerName,
            LoanDate = now,
            // Due date only when the admin has set a loan period for the item
            DueDate = item.LoanPeriodDays is int days ? now.AddDays(days) : null
        };

        await repo.AddLoanAsync(loan);
        return loan;
    }

    public async Task ReturnAsync(int loanId, string userId, bool isAdmin = false)
    {
        var loan = await repo.GetLoanAsync(loanId)
            ?? throw new LoanException("Lånet finnes ikke.");

        if (!loan.IsActive)
            throw new LoanException("Lånet er allerede levert.");

        // Users can only return their own loans; admin can return any
        if (!isAdmin && loan.UserId != userId)
            throw new LoanException("Du kan bare levere dine egne lån.");

        loan.ReturnedAt = clock.GetUtcNow().UtcDateTime;
        await repo.UpdateLoanAsync(loan);
    }

    public Task<List<Loan>> GetMyActiveLoansAsync(string userId)
        => repo.GetActiveLoansForUserAsync(userId);
}
