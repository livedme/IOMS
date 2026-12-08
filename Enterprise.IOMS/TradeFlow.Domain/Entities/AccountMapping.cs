using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities;

public class AccountMapping : BaseEntity
{
    public TransactionType TransactionType { get; set; }
    public string MappingKey { get; set; } = string.Empty;
    public Guid ChartOfAccountId { get; set; }
    public ChartOfAccount ChartOfAccount { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
