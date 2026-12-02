using Utlaan.Core.Models;

namespace Utlaan.Core;

// Storage abstraction: Fake in tests, EF Core/Postgres in the web app
public interface ILoanRepository
{
    Task<Item?> GetItemAsync(int itemId);
    Task<Loan?> GetLoanAsync(int loanId);
    Task<Loan?> GetActiveLoanForItemAsync(int itemId);
    Task<List<Loan>> GetActiveLoansForUserAsync(string userId);
    Task AddLoanAsync(Loan loan);
    Task UpdateLoanAsync(Loan loan);
}
