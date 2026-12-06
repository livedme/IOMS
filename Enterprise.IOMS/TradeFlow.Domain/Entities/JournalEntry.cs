using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities;

public class JournalEntry : BaseEntity
{
    public string JournalNo { get; set; } = string.Empty;    
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }
    public JournalStatus Status { get; set; } = JournalStatus.Draft; 
    public TransactionType SourceType { get; set; } = TransactionType.SalesInvoice;    
    public string SourceId { get; set; }
    public bool IsAutoPosted { get; set; }
    public bool IsReversed { get; set; }
    public Guid? ReversalOfId { get; set; }
    public JournalEntry? ReversalOf { get; set; }
    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}
