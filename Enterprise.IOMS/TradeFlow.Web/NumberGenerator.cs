namespace TradeFlow.Shared.Helpers;

public static class NumberGenerator
{
    private static readonly Random _random = new();

    public static string GenerateOrderNumber(string prefix = "S")
        => $"{prefix}-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateInvoiceNumber(string prefix)
        => $"{prefix}-Inv-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateQuoteNumber()
        => $"QT-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateRfqNumber()
        => $"RFQ-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateReturnNumber(string prefix = "RET")
        => $"{prefix}-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateDeliveryNoteNumber()
        => $"DN-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateCreditNoteNumber()
        => $"CN-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateDebitNoteNumber()
        => $"DBN-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateJournalReference()
        => $"JE-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateAccountCode()
      => $"{_random.Next(1000, 5999)}"; //$"AC-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";

    public static string GenerateCode(string prefix) => $"{prefix}-{DateTime.UtcNow:yyMMdd}{_random.Next(10, 999999)}";//$"{prefix}-{DateTime.UtcNow:yyMMdd}{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";

}
