using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.DTOs;

// ─────────────────────────────────────────────────────────────────────────────
// Reporting and detail projections.
//
// These exist because the report pages used to run their own EF queries against the
// page's scoped ApplicationDbContext. The queries are unchanged — they only moved
// behind IReportsService and now return DTOs instead of tracked entities — but the
// shape is fixed here so the pages no longer need a data-access dependency.
// ─────────────────────────────────────────────────────────────────────────────

// ── Sales report ──
public record SalesReportOrderItemDto(string ProductName, int Quantity, decimal LineTotalPrice);

public record SalesReportOrderDto(
    string OrderNumber,
    DateTime OrderDate,
    string CustomerName,
    OrderStatus Status,
    decimal TotalAmount,
    List<SalesReportOrderItemDto> Items);

public record SalesReportInvoiceDto(
    Guid? CustomerId,
    string CustomerName,
    DateTime InvoiceDate,
    decimal TotalAmount);

public record SalesReportPaymentDto(
    Guid? CustomerId,
    DateTime PaymentDate,
    PaymentMethod PaymentMethod,
    decimal Amount);

/// <summary>
/// Source rows for the sales report. The page keeps the grouping, the running totals and
/// the chart series, so the service only has to return the three sets it used to load.
/// </summary>
public record SalesReportDataDto(
    List<SalesReportOrderDto> Orders,
    List<SalesReportInvoiceDto> Invoices,
    List<SalesReportPaymentDto> Payments);

// ── Inventory report ──
public record InventoryStockRowDto(
    string ProductName,
    string SKU,
    string WarehouseName,
    int Quantity,
    int Reserved,
    int Available,
    decimal Value);

public record StockMovementReportRowDto(
    DateTime MovementDate,
    string ProductName,
    string WarehouseName,
    string MovementType,
    int Quantity,
    string? Reference,
    string? Notes);

public record InventoryValuationRowDto(
    string ProductName,
    string SKU,
    int TotalQuantity,
    decimal CostPrice,
    decimal TotalValue);

public record InventoryReportDataDto(
    List<InventoryStockRowDto> Stock,
    List<StockMovementReportRowDto> Movements,
    List<InventoryValuationRowDto> Valuation);

// ── Tax report ──
public record TaxRateReportRowDto(string TaxName, decimal Rate);

public record TaxPeriodRowDto(DateTime Period, decimal OutputTax, decimal InputTax);

public record TaxReportDto(
    decimal OutputTax,
    decimal InputTax,
    decimal NetTax,
    List<TaxRateReportRowDto> TaxRates,
    List<TaxPeriodRowDto> Periods);

// ── Costing and ABC ──
public record InventoryCostingRowDto(
    Guid ProductId,
    string ProductName,
    string SKU,
    int TotalQuantity,
    decimal UnitCost);

public record ProductRevenueRowDto(
    Guid ProductId,
    string ProductName,
    string SKU,
    decimal Revenue,
    int Quantity);

// ── Product detail ──
public record ProductWarehouseStockDto(
    Guid? WarehouseId,
    string? WarehouseName,
    string Code,
    int Quantity,
    int ReservedQuantity,
    int AvailableQuantity);

public record ProductOrderLineDto(
    Guid OrderId,
    string OrderNumber,
    string PartyName,
    DateTime OrderDate,
    string Status,
    int Quantity,
    decimal UnitPrice);

/// <summary>
/// Everything the product detail screen renders, in one round trip. Replaces eight queries
/// issued straight off the page context, which tracked a product plus its category tree and
/// inventory graph just to render a read-only view.
/// </summary>


// ── Accounting ──
public record StatementInvoiceRowDto(Guid Id, string InvoiceNumber, DateTime InvoiceDate, decimal TotalAmount, decimal PaidAmount, bool IsInitialInvoice, InvoiceType InvoiceType);

public record StatementPaymentRowDto(Guid Id, string PaymentNumber, DateTime PaymentDate, decimal Amount, PaymentType PaymentType);

public record CustomerStatementDto(
    List<StatementInvoiceRowDto> Invoices,
    List<StatementPaymentRowDto> Payments);

public record CustomerLedgerLineDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    DateTime Date,
    string Type,
    string Reference,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance);

public record CustomerLedgerDto(
    DateTime? From,
    DateTime? To,
    List<CustomerLedgerLineDto> Lines,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal Balance);

public record SupplierLedgerLineDto(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    DateTime Date,
    string Type,
    string Reference,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance);

public record SupplierLedgerDto(
    DateTime? From,
    DateTime? To,
    List<SupplierLedgerLineDto> Lines,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal Balance);

public record GeneralLedgerLineDto(
    DateTime EntryDate,
    string EntryNumber,
    string AccountCode,
    string AccountName,
    string? Description,
    decimal Debit,
    decimal Credit);

public record PaymentListItemDto(
    Guid Id,
    string PaymentNumber,
    DateTime PaymentDate,
    PaymentType PaymentType,
    PaymentMethod PaymentMethod,
    PaymentStatus Status,
    decimal Amount,
    string? Reference,
    string? Notes,
    string? PaymentMediaName,
    string? AccountName,
    string? AccountNumber,
    string? CheckOrCardNumber,
    Guid? InvoiceId,
    string? InvoiceNumber,
    string PartyName);

// ── Pickers ──
public record PurchaseOrderOptionDto(
    Guid Id,
    string OrderNumber,
    DateTime PurchaseDate,
    PurchaseOrderStatus Status);

public record InvoiceOptionDto(Guid Id, string InvoiceNumber, decimal TotalAmount, decimal PaidAmount, decimal BalanceDue, string Name, string Email);

public record TrialBalanceDto(DateTime AsOfDate, List<TrialBalanceLineDto> Lines,
    decimal TotalDebits, decimal TotalCredits);

public record TrialBalanceLineDto(string AccountCode, string AccountName, AccountType AccountType,
    decimal Debit, decimal Credit);

public record ProfitAndLossDto(DateTime From, DateTime To, decimal TotalRevenue,
    decimal TotalExpenses, decimal NetProfit, List<PnlLineDto> RevenueLines,
    List<PnlLineDto> ExpenseLines);

public record PnlLineDto(string AccountCode, string AccountName, decimal Amount);

public record BalanceSheetDto(DateTime AsOfDate, decimal TotalAssets, decimal TotalLiabilities,
    decimal TotalEquity, List<BsLineDto> Assets, List<BsLineDto> Liabilities,
    List<BsLineDto> Equity);

public record BsLineDto(string AccountCode, string AccountName, decimal Amount);

// AR/AP Aging
public record AgingReportDto(string EntityName, Guid EntityId, decimal Current,
    decimal Days1to30, decimal Days31to60, decimal Days61to90, decimal Days90Plus, decimal Total);

// ── Stock report ──
public record StockReportRowDto(string ProductName, string SKU, string WarehouseName,
    int Quantity, int Reserved, int Available, decimal UnitCost, decimal StockValue);

// ── Product ledger ──
public record ProductLedgerRowDto(Guid Id, DateTime Date, string Type, string Reference,
    string? Notes, string? FromWarehouse, string? ToWarehouse, int Quantity, int RunningBalance);

public record ProductLedgerDto(Guid ProductId, string ProductName, string SKU, string? Unit,
    decimal CostPrice, decimal SellingPrice, int OpeningBalance, int ClosingBalance,
    List<ProductLedgerRowDto> Rows);

// ── Daily purchase report ──
public record DailyPurchaseSummaryDto(DateTime Date, int OrderCount, int TotalQuantity,
    decimal SubTotal, decimal TaxAmount, decimal TotalAmount, decimal PaidAmount, decimal DueAmount);

public record PurchaseReportDetailDto(Guid Id, string OrderNumber, DateTime PurchaseDate,
    string SupplierName, PurchaseOrderStatus Status, int TotalQuantity, decimal SubTotal,
    decimal TaxAmount, decimal TotalAmount, decimal PaidAmount, decimal DueAmount);

public record DailyPurchaseReportDto(List<DailyPurchaseSummaryDto> Daily,
    List<PurchaseReportDetailDto> Orders, decimal TotalQuantity, decimal TotalAmount,
    decimal TotalPaid, decimal TotalDue);

// ── Daily sales report ──
public record DailySalesSummaryDto(DateTime Date, int OrderCount, int TotalQuantity,
    decimal SubTotal, decimal TaxAmount, decimal TotalAmount, decimal PaidAmount, decimal DueAmount);

public record SalesReportDetailDto(Guid Id, string OrderNumber, DateTime OrderDate,
    string CustomerName, OrderStatus Status, int TotalQuantity, decimal SubTotal,
    decimal TaxAmount, decimal TotalAmount, decimal PaidAmount, decimal DueAmount);

public record DailySalesReportDto(List<DailySalesSummaryDto> Daily,
    List<SalesReportDetailDto> Orders, decimal TotalQuantity, decimal TotalAmount,
    decimal TotalPaid, decimal TotalDue);

// ── Store change report ──
public record StoreChangeRowDto(Guid Id, string TransferNumber, DateTime TransferDate,
    string FromWarehouse, string? ToWarehouse, string? ToBranch, int ItemCount,
    int TotalQuantity, StockTransferStatus Status, string? Notes);

public record StoreChangeReportDto(List<StoreChangeRowDto> Rows, int TotalTransfers, int TotalQuantity);

// ── Party details ──
public record PartyDetailRowDto(Guid Id, string Name, string PartyType, string? ContactPerson,
    string? Phone, string? Email, string? Address, string? City, string? State,
    string? Country, string? PaymentTerms, bool IsActive);

// ── Inventory monitoring ──
public record InventoryMonitoringRowDto(Guid ProductId, string ProductName, string SKU,
    int OnHand, int Reserved, int Available, int ReorderLevel, int Shortfall, string Status);

// ── Customer due and advance ──
public record CustomerDueAdvanceRowDto(Guid CustomerId, string CustomerName, string? Phone,
    decimal Invoiced, decimal Received, decimal Due, decimal Advance);

public record CustomerDueAdvanceReportDto(List<CustomerDueAdvanceRowDto> Rows,
    decimal TotalDue, decimal TotalAdvance);

// ── Fast / slow moving products ──
public record ProductSalesRankDto(Guid ProductId, string ProductName, string SKU,
    int UnitsSold, decimal Revenue, decimal CostValue, decimal GrossProfit);

public record FastSlowSaleReportDto(List<ProductSalesRankDto> Rows);

// ── Cash book ──
public record CashBookAccountDto(Guid Id, string Code, string Name);

public record CashBookLineDto(Guid Id, DateTime Date, string JournalNo, string AccountCode,
    string AccountName, string? Description, decimal Debit, decimal Credit, decimal RunningBalance);

public record CashBookDto(Guid? AccountId, string AccountName, DateTime From, DateTime To,
    decimal OpeningBalance, decimal TotalReceipts, decimal TotalPayments, decimal ClosingBalance,
    List<CashBookLineDto> Lines);

// ── Ledger book ──
public record LedgerBookRowDto(Guid AccountId, string AccountCode, string AccountName,
    AccountType AccountType, decimal OpeningBalance, decimal TotalDebit, decimal TotalCredit,
    decimal ClosingBalance);

public record LedgerBookDto(DateTime? From, DateTime? To, List<LedgerBookRowDto> Accounts);

// ── Cash sale / due sale ──
public record CashDueSaleRowDto(Guid OrderId, string OrderNumber, DateTime OrderDate,
    string CustomerName, string SaleType, decimal TotalAmount, decimal PaidAmount,
    decimal DueAmount, OrderStatus Status);

public record CashDueSaleReportDto(List<CashDueSaleRowDto> Rows, decimal CashSalesTotal,
    decimal DueSalesTotal, decimal TotalSales, decimal TotalCollected, decimal TotalOutstanding);

// ── Sundry debtors / creditors ──
public record SundryDebtorRowDto(Guid CustomerId, string CustomerName, string? Phone,
    string? Email, string? Address, int InvoiceCount, decimal Invoiced, decimal Paid,
    decimal Outstanding);

public record SundryCreditorRowDto(Guid SupplierId, string SupplierName, string? Phone,
    string? Email, string? Address, int InvoiceCount, decimal Billed, decimal Paid,
    decimal Outstanding);

// ── Daily trading statement ──
public record DailyTradingRowDto(DateTime Date, decimal Sales, decimal SalesReturns,
    decimal NetSales, decimal Purchases, decimal PurchaseReturns, decimal CostOfGoods,
    decimal GrossProfit, decimal Expenses, decimal NetProfit);

public record DailyTradingStatementDto(DateTime From, DateTime To,
    List<DailyTradingRowDto> Rows, decimal TotalSales, decimal TotalNetSales,
    decimal TotalCostOfGoods, decimal TotalGrossProfit, decimal TotalExpenses,
    decimal TotalNetProfit);
