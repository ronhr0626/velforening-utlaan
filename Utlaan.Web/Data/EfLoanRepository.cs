using Microsoft.EntityFrameworkCore;
using Npgsql;
using Utlaan.Core;
using Utlaan.Core.Models;

namespace Utlaan.Web.Data;

// Real repository: stores loans in Postgres via EF Core
public class EfLoanRepository(ApplicationDbContext db) : ILoanRepository
{
    public Task<Item?> GetItemAsync(int itemId)
        => db.Items.FirstOrDefaultAsync(i => i.Id == itemId);

    public Task<Loan?> GetLoanAsync(int loanId)
        => db.Loans.Include(l => l.Item).FirstOrDefaultAsync(l => l.Id == loanId);

    public Task<Loan?> GetActiveLoanForItemAsync(int itemId)
        => db.Loans.FirstOrDefaultAsync(l => l.ItemId == itemId && l.ReturnedAt == null);

    public Task<List<Loan>> GetActiveLoansForUserAsync(string userId)
        => db.Loans
            .Include(l => l.Item)
            .Where(l => l.UserId == userId && l.ReturnedAt == null)
            .OrderBy(l => l.LoanDate)
            .ToListAsync();

    public async Task AddLoanAsync(Loan loan)
    {
        db.Loans.Add(loan);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two users clicked at the same time; the unique index stopped the second one
            db.Entry(loan).State = EntityState.Detached;
            throw new LoanException("Gjenstanden ble akkurat lånt av noen andre.");
        }
    }

    public Task UpdateLoanAsync(Loan loan) => db.SaveChangesAsync();
}
