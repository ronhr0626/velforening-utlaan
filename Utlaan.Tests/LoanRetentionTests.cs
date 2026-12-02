using Utlaan.Core;
using Utlaan.Core.Models;

namespace Utlaan.Tests;

public class LoanRetentionTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Loan ReturnedLoan(DateTime returnedAt) => new()
    {
        UserId = "user-a",
        BorrowerName = "Anna",
        LoanDate = returnedAt.AddDays(-3),
        ReturnedAt = returnedAt
    };

    [Fact]
    public void ReturnedLoan_OlderThanPeriod_IsDue()
    {
        var loan = ReturnedLoan(Now.AddMonths(-13));

        Assert.True(LoanRetention.IsDue(loan, Now, 12));
    }

    [Fact]
    public void ReturnedLoan_NewerThanPeriod_IsNotDue()
    {
        var loan = ReturnedLoan(Now.AddMonths(-11));

        Assert.False(LoanRetention.IsDue(loan, Now, 12));
    }

    [Fact]
    public void ActiveLoan_IsNeverDue()
    {
        var loan = new Loan { UserId = "user-a", BorrowerName = "Anna", LoanDate = Now.AddYears(-5) };

        Assert.False(LoanRetention.IsDue(loan, Now, 12));
    }

    [Fact]
    public void AlreadyAnonymizedLoan_IsNotDue()
    {
        var loan = ReturnedLoan(Now.AddMonths(-24));
        LoanRetention.Anonymize(loan);

        Assert.False(LoanRetention.IsDue(loan, Now, 12));
    }

    [Fact]
    public void Anonymize_RemovesNameAndUserLink()
    {
        var loan = ReturnedLoan(Now.AddMonths(-13));

        LoanRetention.Anonymize(loan);

        Assert.Equal(LoanRetention.AnonymizedName, loan.BorrowerName);
        Assert.Equal(LoanRetention.AnonymizedUserId, loan.UserId);
        Assert.NotNull(loan.ReturnedAt);
    }
}
