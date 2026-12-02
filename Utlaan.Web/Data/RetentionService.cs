using Microsoft.EntityFrameworkCore;
using Utlaan.Core;
using Utlaan.Core.Models;

namespace Utlaan.Web.Data;

// Anonymizes old loans and removes members, according to the admin's retention settings
public class RetentionService(ApplicationDbContext db, TimeProvider clock)
{
    // Returns the single settings row, creating it with defaults the first time
    public async Task<RetentionSettings> GetSettingsAsync()
    {
        var settings = await db.RetentionSettings.FirstOrDefaultAsync();
        if (settings is null)
        {
            settings = new RetentionSettings { AutoAnonymize = false, RetentionMonths = 12 };
            db.RetentionSettings.Add(settings);
            await db.SaveChangesAsync();
        }
        return settings;
    }

    // Saves changes made to the settings returned by GetSettingsAsync
    public Task SaveAsync() => db.SaveChangesAsync();

    // Same rule as LoanRetention.IsDue, written so EF Core can run it in the database
    private IQueryable<Loan> DueLoans(int months)
    {
        var cutoff = LoanRetention.Cutoff(clock.GetUtcNow().UtcDateTime, months);
        return db.Loans.Where(l => l.ReturnedAt != null
                                && l.ReturnedAt <= cutoff
                                && l.UserId != LoanRetention.AnonymizedUserId);
    }

    public async Task<int> CountDueAsync()
    {
        var settings = await GetSettingsAsync();
        return await DueLoans(settings.RetentionMonths).CountAsync();
    }

    // The loans that will be anonymized on the next run, oldest first
    public async Task<List<Loan>> GetDueLoansAsync()
    {
        var settings = await GetSettingsAsync();
        return await DueLoans(settings.RetentionMonths)
            .Include(l => l.Item)
            .OrderBy(l => l.ReturnedAt)
            .ToListAsync();
    }

    // Loans that have already been anonymized (by the job or by deleting a member)
    public Task<int> CountAnonymizedAsync()
        => db.Loans.CountAsync(l => l.UserId == LoanRetention.AnonymizedUserId);

    public async Task<int> AnonymizeDueAsync()
    {
        var settings = await GetSettingsAsync();
        var loans = await DueLoans(settings.RetentionMonths).ToListAsync();

        foreach (var loan in loans)
            LoanRetention.Anonymize(loan);

        settings.LastRunAt = clock.GetUtcNow().UtcDateTime;
        settings.LastRunCount = loans.Count;
        await db.SaveChangesAsync();
        return loans.Count;
    }

    public Task<bool> HasActiveLoansAsync(string userId)
        => db.Loans.AnyAsync(l => l.UserId == userId && l.ReturnedAt == null);

    // Used when a member is deleted: their name is removed from all their loans
    public async Task<int> AnonymizeUserLoansAsync(string userId)
    {
        var loans = await db.Loans.Where(l => l.UserId == userId).ToListAsync();

        foreach (var loan in loans)
            LoanRetention.Anonymize(loan, LoanRetention.FormerMemberName);

        await db.SaveChangesAsync();
        return loans.Count;
    }
}
