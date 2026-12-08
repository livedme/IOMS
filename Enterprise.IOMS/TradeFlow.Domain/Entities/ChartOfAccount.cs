using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities;

public class ChartOfAccount : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public Guid? ParentAccountId { get; set; }
    public ChartOfAccount? ParentAccount { get; set; }
    public NormalBalance NormalBalance { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsPostable { get; set; } = true;
    public bool IsSystemAccount { get; set; }
    public Guid? CurrencyId { get; set; }
    public Currency? Currency { get; set; }

    public ICollection<ChartOfAccount> SubAccounts { get; set; } = new List<ChartOfAccount>();
    public ICollection<JournalEntryLine> JournalEntryLines { get; set; } = new List<JournalEntryLine>();
}
