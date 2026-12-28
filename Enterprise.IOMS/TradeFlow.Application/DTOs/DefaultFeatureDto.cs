namespace TradeFlow.Application.DTOs;

public sealed class DefaultFeatureDto
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsConfigured { get; set; }
    public int ExistingCount { get; set; }
}
