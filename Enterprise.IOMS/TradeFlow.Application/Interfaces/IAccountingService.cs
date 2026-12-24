using TradeFlow.Application.DTOs;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Interfaces;

public interface IAccountingService
{
    Task<Guid> CreateJournalEntry(CreateJournalEntryDto dto);
    Task AutoPostSalesEntry(string salesOrderId, decimal amount, decimal costAmount, decimal taxAmount = 0,
        decimal discountAmount = 0, decimal freightRevenue = 0);
    Task AutoPostPurchaseEntry(string purchaseOrderId, decimal amount, decimal taxAmount = 0,
        decimal discountAmount = 0, decimal freightExpense = 0);
    Task AutoPostPurchasePayment(string purchaseOrderNumber, decimal amount,
        PaymentMethod paymentMethod = PaymentMethod.Cash);
    Task AutoPostSalesReturn(string returnNumber, decimal amount, decimal costAmount);
    Task AutoPostPurchaseReturn(string returnNumber, decimal amount, decimal taxAmount = 0);
    Task AutoPostCreditNote(string creditNoteNumber, decimal amount);
    Task AutoPostDebitNote(string debitNoteNumber, decimal amount);
    Task<Guid> RecordExpense(string expenseNumber, DateTime expenseDate, decimal amount, decimal taxAmount,
        Guid expenseAccountId, Guid paymentAccountId, Guid? supplierId, string? description);
    Task CloseAccountingPeriod(DateTime startDate, DateTime endDate);
    Task<List<AccountMappingDto>> GetAccountMappings();
    Task<Guid> SaveAccountMapping(SaveAccountMappingDto dto);
    Task DeleteAccountMapping(Guid id);
    Task<Guid> PostOpeningBalance(DateTime openingDate, Guid accountId, decimal amount,
        string? description);
    Task ReverseJournalEntry(Guid journalEntryId, string reason);
    Task<TrialBalanceDto> GetTrialBalance(DateTime asOfDate);
    Task<ProfitAndLossDto> GetProfitAndLoss(DateTime from, DateTime to);
    Task<BalanceSheetDto> GetBalanceSheet(DateTime asOfDate);
    Task<PagedResult<JournalEntryDto>> GetJournalEntries(string? search, int page, int pageSize);
    Task<PagedResult<AccountModelDto>> GetAccounts(string? search, AccountType? type, int page, int pageSize);
    Task<List<AccountModelDto>> GetChartOfAccounts();
    Task<Guid> CreateAccount(AccountModelDto dto);
    Task UpdateAccount(AccountModelDto dto);
    Task DeleteAccount(Guid id);
    Task RecordPayment(CreatePaymentDto dto);
    Task RecordPayment(RecordPaymentDto dto);
    Task<List<AgingReportDto>> GetArAging();
    Task<List<AgingReportDto>> GetApAging();

    /// <summary>
    /// Journal lines for the ledger screen, unfiltered when an argument is null. The page was
    /// composing this against the context, including the <c>JournalEntry</c> and <c>ChartOfAccount</c>
    /// includes the projection needs.
    /// </summary>
    Task<List<GeneralLedgerLineDto>> GetGeneralLedgerLines(Guid? accountId, DateTime? from, DateTime? to);

    /// <summary>Most recent payments with their counterparty resolved, for the payments screen.</summary>
    Task<List<PaymentListItemDto>> GetRecentPayments(int count);
    Task<PaymentListItemDto?> GetPaymentListItemAsync(Guid id);
    Task<List<(string id, string Name)>> GetPaymentsBySource(TransactionType type);

    Task<CustomerLedgerDto> GetCustomerLedger(Guid? customerId, DateTime? from, DateTime? to);
    Task<SupplierLedgerDto> GetSupplierLedger(Guid? supplierId, DateTime? from, DateTime? to);

    /// <summary>Invoices and payments for one customer over a window, for the statement screen.</summary>
    Task<CustomerStatementDto> GetCustomerStatement(Guid customerId, DateTime from, DateTime to);
    Task<CustomerStatementDto> GetSupplierStatement(Guid supplierId, DateTime from, DateTime to);
    
}
