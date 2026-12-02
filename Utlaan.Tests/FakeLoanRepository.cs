using Utlaan.Core;
using Utlaan.Core.Models;

namespace Utlaan.Tests;

// In-memory repository for unit tests
public class FakeLoanRepository : ILoanRepository
{
    public List<Item> Items { get; } = [];
    public List<Loan> Loans { get; } = [];
    private int _nextLoanId = 1;

    public Task<Item?> GetItemAsync(int itemId)
        => Task.FromResult(Items.FirstOrDefault(i => i.Id == itemId));

    public Task<Loan?> GetLoanAsync(int loanId)
        => Task.FromResult(Loans.FirstOrDefault(l => l.Id == loanId));

    public Task<Loan?> GetActiveLoanForItemAsync(int itemId)
        => Task.FromResult(Loans.FirstOrDefault(l => l.ItemId == itemId && l.IsActive));

    public Task<List<Loan>> GetActiveLoansForUserAsync(string userId)
        => Task.FromResult(Loans.Where(l => l.UserId == userId && l.IsActive).ToList());

    public Task AddLoanAsync(Loan loan)
    {
        loan.Id = _nextLoanId++;
        Loans.Add(loan);
        return Task.CompletedTask;
    }

    public Task UpdateLoanAsync(Loan loan) => Task.CompletedTask;
}
