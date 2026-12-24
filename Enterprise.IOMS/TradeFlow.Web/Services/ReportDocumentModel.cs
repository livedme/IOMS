namespace TradeFlow.Web.Services;

public sealed record ReportColumn(string Header, bool Right = false);

public sealed record ReportSection(
    string Title,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyList<string>? TotalRow = null,
    string EmptyText = "No records found.");

public sealed record ReportKpi(string Label, string Value);

public sealed record ReportDocumentModel(
    string Title,
    string Reference,
    IReadOnlyList<ReportKpi> Kpis,
    IReadOnlyList<ReportSection> Sections);
