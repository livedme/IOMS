namespace TradeFlow.Application.DTOs;

public sealed class ClearableTableDto
{
    public string TableName { get; set; } = string.Empty;
    public long RowCount { get; set; }
}
