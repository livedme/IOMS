using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities;

public class Expense : BaseEntity
{
    public string ExpenseNumber { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public Guid ExpenseAccountId { get; set; }
    public ChartOfAccount ExpenseAccount { get; set; } = null!;
    public Guid PaymentAccountId { get; set; }
    public ChartOfAccount PaymentAccount { get; set; } = null!;
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string? Description { get; set; }
    public bool IsPosted { get; set; }
}
