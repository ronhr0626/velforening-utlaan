using Utlaan.Core;
using Utlaan.Core.Models;

namespace Utlaan.Tests;

public class LoanServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private readonly FakeLoanRepository _repo = new();
    private readonly LoanService _service;

    public LoanServiceTests()
    {
        _repo.Items.Add(new Item { Id = 1, Name = "Lawn mower" });
        _repo.Items.Add(new Item { Id = 2, Name = "Kayak" });
        _service = new LoanService(_repo, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Borrow_AvailableItem_CreatesLoanWithDates()
    {
        var loan = await _service.BorrowAsync(1, "user-a", "Anna");

        Assert.Equal(1, loan.ItemId);
        Assert.Equal("Anna", loan.BorrowerName);
        Assert.Equal(Now.UtcDateTime, loan.LoanDate);
        Assert.Equal(Now.UtcDateTime.AddDays(LoanService.LoanPeriodDays), loan.DueDate);
        Assert.True(loan.IsActive);
    }

    [Fact]
    public async Task Borrow_ItemAlreadyOnLoan_Throws()
    {
        await _service.BorrowAsync(1, "user-a", "Anna");

        await Assert.ThrowsAsync<LoanException>(() => _service.BorrowAsync(1, "user-b", "Bjørn"));
    }

    [Fact]
    public async Task Borrow_UnknownItem_Throws()
    {
        await Assert.ThrowsAsync<LoanException>(() => _service.BorrowAsync(99, "user-a", "Anna"));
    }

    [Fact]
    public async Task Return_OwnLoan_MakesItemAvailableAgain()
    {
        var loan = await _service.BorrowAsync(1, "user-a", "Anna");

        await _service.ReturnAsync(loan.Id, "user-a");

        Assert.False(loan.IsActive);
        var newLoan = await _service.BorrowAsync(1, "user-b", "Bjørn");
        Assert.Equal("Bjørn", newLoan.BorrowerName);
    }

    [Fact]
    public async Task Return_OtherUsersLoan_Throws()
    {
        var loan = await _service.BorrowAsync(1, "user-a", "Anna");

        await Assert.ThrowsAsync<LoanException>(() => _service.ReturnAsync(loan.Id, "user-b"));
    }

    [Fact]
    public async Task Return_AsAdmin_CanReturnOtherUsersLoan()
    {
        var loan = await _service.BorrowAsync(1, "user-a", "Anna");

        await _service.ReturnAsync(loan.Id, "admin", isAdmin: true);

        Assert.False(loan.IsActive);
    }

    [Fact]
    public async Task Return_AlreadyReturned_Throws()
    {
        var loan = await _service.BorrowAsync(1, "user-a", "Anna");
        await _service.ReturnAsync(loan.Id, "user-a");

        await Assert.ThrowsAsync<LoanException>(() => _service.ReturnAsync(loan.Id, "user-a"));
    }

    [Fact]
    public async Task GetMyActiveLoans_ReturnsOnlyOwnActiveLoans()
    {
        var annasLoan = await _service.BorrowAsync(1, "user-a", "Anna");
        await _service.BorrowAsync(2, "user-b", "Bjørn");

        var before = await _service.GetMyActiveLoansAsync("user-a");
        await _service.ReturnAsync(annasLoan.Id, "user-a");
        var after = await _service.GetMyActiveLoansAsync("user-a");

        Assert.Single(before);
        Assert.Empty(after);
    }
}