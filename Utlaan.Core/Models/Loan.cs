namespace Utlaan.Core.Models;

// One loan of one item by one user
public class Loan
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public Item? Item { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string BorrowerName { get; set; } = string.Empty;
    public DateTime LoanDate { get; set; }

    // Null when the item has no loan period
    public DateTime? DueDate { get; set; }

    public DateTime? ReturnedAt { get; set; }

    // A loan is active until the item is returned
    public bool IsActive => ReturnedAt is null;
}
