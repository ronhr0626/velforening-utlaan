namespace Utlaan.Core.Models;

// An item that residents can borrow
public class Item
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Loan period in days; null means loans of this item have no due date
    public int? LoanPeriodDays { get; set; }
}
