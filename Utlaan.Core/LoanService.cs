using Utlaan.Core.Models;

namespace Utlaan.Core;

// Thrown when a loan rule is broken
public class LoanException(string message) : Exception(message);

// All lending rules live here
public class LoanService(ILoanRepository repo, TimeProvider clock)
{
    public const int LoanPeriodDays = 14;

    public async Task<Loan> BorrowAsync(int itemId, string userId, string borrowerName)
    {
        var item = await repo.GetItemAsync(itemId)
            ?? throw new LoanException("Item not found.");

        // An item cannot be borrowed by two users at the same time
        if (await repo.GetActiveLoanForItemAsync(itemId) is not null)
            throw new LoanException($"{item.Name} is already on loan.");

        var now = clock.GetUtcNow().UtcDateTime;
        var loan = new Loan
        {
            ItemId = itemId,
            UserId = userId,
            BorrowerName = borrowerName,
            LoanDate = now,
            DueDate = now.AddDays(LoanPeriodDays)
        };

        await repo.AddLoanAsync(loan);
        return loan;
    }

    public async Task ReturnAsync(int loanId, string userId, bool isAdmin = false)
    {
        var loan = await repo.GetLoanAsync(loanId)
            ?? throw new LoanException("Loan not found.");

        if (!loan.IsActive)
            throw new LoanException("Loan is already returned.");

        // Users can only return their own loans; admin can return any
        if (!isAdmin && loan.UserId != userId)
            throw new LoanException("You can only return your own loans.");

        loan.ReturnedAt = clock.GetUtcNow().UtcDateTime;
        await repo.UpdateLoanAsync(loan);
    }

    public Task<List<Loan>> GetMyActiveLoansAsync(string userId)
        => repo.GetActiveLoansForUserAsync(userId);
}