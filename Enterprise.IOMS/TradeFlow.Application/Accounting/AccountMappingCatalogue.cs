using TradeFlow.Domain.Enums;
using TradeFlow.Shared.Constants;

namespace TradeFlow.Application.Accounting;

/// <summary>
/// A suggested account role from the Avancer IOMS account-mapping catalogue. Definitions are
/// guidance for the configuration screen; the actual account each key posts to is chosen per
/// company through <c>AccountMapping</c>.
/// </summary>
public sealed record AccountMappingDefinition(
    TransactionType TransactionType,
    string Group,
    string MappingKey,
    string DefaultAccountName,
    AccountType AccountType,
    bool IsRequired);

/// <summary>
/// Master list of mapping keys from <c>Account MappingKeys.md</c>. Keys are scoped to the
/// existing <see cref="TransactionType"/> values so the mapping screen can offer the relevant
/// catalogue without changing the persisted transaction model.
/// </summary>
public static class AccountMappingCatalogue
{
    private const string Sales = "Sales";
    private const string SalesReturns = "Sales Returns";
    private const string Purchase = "Purchase";
    private const string PurchaseReturns = "Purchase Returns";
    private const string CustomerPayments = "Customer Payments";
    private const string SupplierPayments = "Supplier Payments";
    private const string Expenses = "Expenses";
    private const string InventoryAdjustments = "Inventory Adjustments";
    private const string Tax = "Tax";
    private const string BankAndCash = "Bank and Cash";
    private const string FixedAssets = "Fixed Assets";
    private const string OpeningBalances = "Opening Balances and Equity";
    private const string CurrencyAndRounding = "Foreign Currency and Rounding";
    private const string CreditNotes = "Credit Notes";
    private const string DebitNotes = "Debit Notes";

    public static IReadOnlyList<AccountMappingDefinition> All { get; } =
    [
        // 1. Sales
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesRevenue, "Product Sales Revenue", AccountType.Revenue, true),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesDiscount, "Sales Discount", AccountType.Revenue, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesReturn, "Sales Returns", AccountType.Revenue, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesAllowance, "Sales Allowance", AccountType.Revenue, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.AccountsReceivable, "Accounts Receivable", AccountType.Asset, true),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesTaxPayable, "Output VAT Payable", AccountType.Liability, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesRounding, "Sales Rounding Adjustment", AccountType.Expense, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.SalesFreightRevenue, "Delivery / Freight Revenue", AccountType.Revenue, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.CustomerAdvance, "Customer Advances", AccountType.Liability, false),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.Cogs, "Cost of Goods Sold", AccountType.Expense, true),
        new(TransactionType.SalesInvoice, Sales, AccountMappingKeys.Inventory, "Inventory Control Account", AccountType.Asset, true),

        // 2. Sales Returns
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturn, "Sales Returns", AccountType.Revenue, true),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnTax, "Output VAT Reversal", AccountType.Liability, false),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnReceivable, "Accounts Receivable", AccountType.Asset, true),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnCash, "Cash in Hand", AccountType.Asset, false),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnBank, "Bank Account", AccountType.Asset, false),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnInventory, "Inventory Control Account", AccountType.Asset, true),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnCogs, "Cost of Goods Sold Reversal", AccountType.Expense, true),
        new(TransactionType.SalesReturn, SalesReturns, AccountMappingKeys.SalesReturnDamage, "Damaged Inventory Expense", AccountType.Expense, false),

        // 3. Purchase
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.Inventory, "Inventory Control Account", AccountType.Asset, true),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.AccountsPayable, "Accounts Payable", AccountType.Liability, true),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.PurchaseExpense, "Purchase Expense", AccountType.Expense, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.PurchaseDiscount, "Purchase Discount", AccountType.Expense, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.PurchaseReturn, "Purchase Returns", AccountType.Expense, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.PurchaseTax, "Input VAT Receivable", AccountType.Asset, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.PurchaseFreight, "Freight Inward", AccountType.Asset, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.PurchaseRounding, "Purchase Rounding Adjustment", AccountType.Expense, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.SupplierAdvance, "Supplier Advances", AccountType.Asset, false),
        new(TransactionType.PurchaseInvoice, Purchase, AccountMappingKeys.Grni, "Goods Received Not Invoiced", AccountType.Liability, false),

        // 4. Purchase Returns
        new(TransactionType.PurchaseReturn, PurchaseReturns, AccountMappingKeys.PurchaseReturn, "Purchase Returns", AccountType.Expense, true),
        new(TransactionType.PurchaseReturn, PurchaseReturns, AccountMappingKeys.PurchaseReturnTax, "Input VAT Reversal", AccountType.Asset, false),
        new(TransactionType.PurchaseReturn, PurchaseReturns, AccountMappingKeys.PurchaseReturnAp, "Accounts Payable", AccountType.Liability, true),
        new(TransactionType.PurchaseReturn, PurchaseReturns, AccountMappingKeys.PurchaseReturnInventory, "Inventory Control Account", AccountType.Asset, true),
        new(TransactionType.PurchaseReturn, PurchaseReturns, AccountMappingKeys.PurchaseReturnCash, "Cash in Hand", AccountType.Asset, false),
        new(TransactionType.PurchaseReturn, PurchaseReturns, AccountMappingKeys.PurchaseReturnBank, "Bank Account", AccountType.Asset, false),

        // 5. Customer Payments
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentCash, "Cash in Hand", AccountType.Asset, true),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentBank, "Bank Account", AccountType.Asset, false),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentMobile, "Mobile Financial Services", AccountType.Asset, false),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentAr, "Accounts Receivable", AccountType.Asset, true),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerAdvance, "Customer Advances", AccountType.Liability, false),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentDiscount, "Cash Discount Allowed", AccountType.Expense, false),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentFee, "Payment Processing Fee", AccountType.Expense, false),
        new(TransactionType.CustomerPayment, CustomerPayments, AccountMappingKeys.CustomerPaymentRounding, "Rounding Adjustment", AccountType.Expense, false),

        // 6. Supplier Payments
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentCash, "Cash in Hand", AccountType.Asset, true),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentBank, "Bank Account", AccountType.Asset, false),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentMobile, "Mobile Financial Services", AccountType.Asset, false),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentAp, "Accounts Payable", AccountType.Liability, true),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierAdvance, "Supplier Advances", AccountType.Asset, false),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentDiscount, "Purchase Discount Received", AccountType.Revenue, false),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentFee, "Bank Charges", AccountType.Expense, false),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentRounding, "Purchase Rounding Adjustment", AccountType.Expense, false),
        new(TransactionType.SupplierPayment, SupplierPayments, AccountMappingKeys.SupplierPaymentWithholdingTax, "Withholding Tax Payable", AccountType.Liability, false),

        // 7. Expenses
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseDefault, "General Expense", AccountType.Expense, true),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseRent, "Rent Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseSalary, "Salary Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseElectricity, "Electricity Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseInternet, "Internet Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseTransport, "Transportation Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseMarketing, "Marketing Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseMaintenance, "Maintenance Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseStationery, "Office Supplies Expense", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseBankCharges, "Bank Charges", AccountType.Expense, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseTax, "Recoverable Input Tax", AccountType.Asset, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpensePayable, "Accounts Payable", AccountType.Liability, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseCash, "Cash in Hand", AccountType.Asset, false),
        new(TransactionType.Expense, Expenses, AccountMappingKeys.ExpenseBank, "Bank Account", AccountType.Asset, false),

        // 8. Inventory Adjustments (posted through manual/general journals)
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.Inventory, "Inventory Control Account", AccountType.Asset, true),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.Cogs, "Cost of Goods Sold", AccountType.Expense, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.InventoryAdjustmentGain, "Inventory Adjustment Gain", AccountType.Revenue, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.InventoryAdjustmentLoss, "Inventory Adjustment Loss", AccountType.Expense, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.InventoryDamage, "Damaged Inventory Expense", AccountType.Expense, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.InventoryShrinkage, "Inventory Shrinkage Expense", AccountType.Expense, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.InventoryWriteoff, "Inventory Write-off Expense", AccountType.Expense, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.StockInTransit, "Stock in Transit", AccountType.Asset, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.Grni, "Goods Received Not Invoiced", AccountType.Liability, false),
        new(TransactionType.JournalEntry, InventoryAdjustments, AccountMappingKeys.InventoryVariance, "Inventory Valuation Variance", AccountType.Expense, false),

        // 9. Tax
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.OutputVat, "Output VAT Payable", AccountType.Liability, false),
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.InputVat, "Input VAT Receivable", AccountType.Asset, false),
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.VatAdjustment, "VAT Adjustment", AccountType.Liability, false),
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.WithholdingTaxPayable, "Withholding Tax Payable", AccountType.Liability, false),
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.WithholdingTaxReceivable, "Withholding Tax Receivable", AccountType.Asset, false),
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.TaxExpense, "Tax Expense", AccountType.Expense, false),
        new(TransactionType.JournalEntry, Tax, AccountMappingKeys.TaxPenalty, "Tax Penalty Expense", AccountType.Expense, false),

        // 10. Bank and Cash
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.CashDefault, "Cash in Hand", AccountType.Asset, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.BankDefault, "Bank Account", AccountType.Asset, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.CashOverage, "Cash Over and Short", AccountType.Revenue, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.CashShortage, "Cash Over and Short", AccountType.Expense, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.BankTransferClearing, "Bank Transfer Clearing", AccountType.Asset, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.BankCharges, "Bank Charges", AccountType.Expense, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.BankInterestIncome, "Interest Income", AccountType.Revenue, false),
        new(TransactionType.JournalEntry, BankAndCash, AccountMappingKeys.BankInterestExpense, "Interest Expense", AccountType.Expense, false),

        // 11. Fixed Assets
        new(TransactionType.JournalEntry, FixedAssets, AccountMappingKeys.FixedAsset, "Fixed Assets", AccountType.Asset, false),
        new(TransactionType.JournalEntry, FixedAssets, AccountMappingKeys.AccumulatedDepreciation, "Accumulated Depreciation", AccountType.Asset, false),
        new(TransactionType.JournalEntry, FixedAssets, AccountMappingKeys.DepreciationExpense, "Depreciation Expense", AccountType.Expense, false),
        new(TransactionType.JournalEntry, FixedAssets, AccountMappingKeys.AssetDisposalGain, "Gain on Asset Disposal", AccountType.Revenue, false),
        new(TransactionType.JournalEntry, FixedAssets, AccountMappingKeys.AssetDisposalLoss, "Loss on Asset Disposal", AccountType.Expense, false),

        // 12. Opening Balances and Equity
        new(TransactionType.JournalEntry, OpeningBalances, AccountMappingKeys.OwnerCapital, "Owner's Capital", AccountType.Equity, false),
        new(TransactionType.JournalEntry, OpeningBalances, AccountMappingKeys.RetainedEarnings, "Retained Earnings", AccountType.Equity, false),
        new(TransactionType.JournalEntry, OpeningBalances, AccountMappingKeys.OpeningBalanceEquity, "Opening Balance Equity", AccountType.Equity, false),
        new(TransactionType.JournalEntry, OpeningBalances, AccountMappingKeys.CurrentYearEarnings, "Current Year Earnings", AccountType.Equity, false),
        new(TransactionType.JournalEntry, OpeningBalances, AccountMappingKeys.Drawings, "Owner's Drawings", AccountType.Equity, false),
        new(TransactionType.JournalEntry, OpeningBalances, AccountMappingKeys.Dividends, "Dividends", AccountType.Equity, false),

        // 13. Foreign Currency and Rounding
        new(TransactionType.JournalEntry, CurrencyAndRounding, AccountMappingKeys.RoundingGain, "Rounding Gain", AccountType.Revenue, false),
        new(TransactionType.JournalEntry, CurrencyAndRounding, AccountMappingKeys.RoundingLoss, "Rounding Loss", AccountType.Expense, false),
        new(TransactionType.JournalEntry, CurrencyAndRounding, AccountMappingKeys.ForeignExchangeGain, "Foreign Exchange Gain", AccountType.Revenue, false),
        new(TransactionType.JournalEntry, CurrencyAndRounding, AccountMappingKeys.ForeignExchangeLoss, "Foreign Exchange Loss", AccountType.Expense, false),
        new(TransactionType.JournalEntry, CurrencyAndRounding, AccountMappingKeys.SuspenseAccount, "Suspense Account", AccountType.Asset, false),

        // Credit / debit notes reuse the return and tax roles defined above.
        new(TransactionType.CreditNote, CreditNotes, AccountMappingKeys.SalesReturn, "Sales Returns", AccountType.Revenue, true),
        new(TransactionType.CreditNote, CreditNotes, AccountMappingKeys.AccountsReceivable, "Accounts Receivable", AccountType.Asset, true),
        new(TransactionType.CreditNote, CreditNotes, AccountMappingKeys.SalesTaxPayable, "Output VAT Payable", AccountType.Liability, false),

        new(TransactionType.DebitNote, DebitNotes, AccountMappingKeys.ExpenseDefault, "General Expense", AccountType.Expense, true),
        new(TransactionType.DebitNote, DebitNotes, AccountMappingKeys.AccountsPayable, "Accounts Payable", AccountType.Liability, true),
        new(TransactionType.DebitNote, DebitNotes, AccountMappingKeys.PurchaseTax, "Input VAT Receivable", AccountType.Asset, false),
    ];

    public static IReadOnlyList<AccountMappingDefinition> For(TransactionType transactionType)
        => All.Where(d => d.TransactionType == transactionType).ToList();

    public static AccountMappingDefinition? Find(TransactionType transactionType, string? mappingKey)
    {
        if (string.IsNullOrWhiteSpace(mappingKey))
            return null;

        return All.FirstOrDefault(d =>
            d.TransactionType == transactionType &&
            string.Equals(d.MappingKey, mappingKey.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Suggested system account code for a catalogue definition. Seeding uses this so every key
    /// starts with a usable default that companies can later remap.
    /// </summary>
    public static string DefaultAccountCode(AccountMappingDefinition definition) =>
        definition.DefaultAccountName switch
        {
            "Accounts Receivable" => AccountCodes.AccountsReceivable,
            "Accounts Payable" => AccountCodes.AccountsPayable,
            "Cash in Hand" => AccountCodes.Cash,
            "Bank Account" => AccountCodes.Bank,
            "Mobile Financial Services" => AccountCodes.MobileWallet,
            "Inventory Control Account" => AccountCodes.Inventory,
            "Stock in Transit" => AccountCodes.StockInTransit,
            "Product Sales Revenue" => AccountCodes.SalesRevenue,
            "Delivery / Freight Revenue" => AccountCodes.FreightRevenue,
            "Interest Income" => AccountCodes.OtherIncome,
            "Purchase Discount" => AccountCodes.PurchaseDiscountReceived,
            "Purchase Discount Received" => AccountCodes.PurchaseDiscountReceived,
            "Purchase Returns" => AccountCodes.PurchaseReturns,
            "Sales Returns" => AccountCodes.SalesReturns,
            "Sales Allowance" => AccountCodes.SalesReturns,
            "Sales Discount" => AccountCodes.SalesReturns,
            "Cost of Goods Sold" => AccountCodes.CostOfGoodsSold,
            "Cost of Goods Sold Reversal" => AccountCodes.CostOfGoodsSold,
            "Output VAT Payable" => AccountCodes.OutputTax,
            "Output VAT Reversal" => AccountCodes.OutputTax,
            "Input VAT Receivable" => AccountCodes.InputTax,
            "Input VAT Reversal" => AccountCodes.InputTax,
            "Recoverable Input Tax" => AccountCodes.InputTax,
            "Retained Earnings" => AccountCodes.RetainedEarnings,
            "Current Year Earnings" => AccountCodes.RetainedEarnings,
            "Owner's Capital" => AccountCodes.OwnersEquity,
            "Opening Balance Equity" => AccountCodes.OpeningBalanceEquity,
            "Owner's Drawings" => AccountCodes.OwnersEquity,
            "Dividends" => AccountCodes.OwnersEquity,
            "Goods Received Not Invoiced" => AccountCodes.Grni,
            "Suspense Account" => AccountCodes.SuspenseAccount,
            "Customer Advances" => AccountCodes.CustomerAdvance,
            "Supplier Advances" => AccountCodes.SupplierAdvance,
            "Fixed Assets" => AccountCodes.FixedAssets,
            "Accumulated Depreciation" => AccountCodes.AccumulatedDepreciation,
            "Depreciation Expense" => AccountCodes.DepreciationExpense,
            "Bank Charges" => AccountCodes.BankCharges,
            "Bank Transfer Clearing" => AccountCodes.Bank,
            "Cash Over and Short" => AccountCodes.OperatingExpenses,
            "Rounding Gain" => AccountCodes.OtherIncome,
            "Rounding Loss" => AccountCodes.OperatingExpenses,
            "Rounding Adjustment" => AccountCodes.OperatingExpenses,
            "Sales Rounding Adjustment" => AccountCodes.OperatingExpenses,
            "Purchase Rounding Adjustment" => AccountCodes.PurchaseRoundingAdjustment,
            "Foreign Exchange Gain" => AccountCodes.OtherIncome,
            "Foreign Exchange Loss" => AccountCodes.ExchangeGainLoss,
            "Withholding Tax Payable" => AccountCodes.WithholdingTaxPayable,
            "Withholding Tax Receivable" => AccountCodes.WithholdingTaxReceivable,
            "Tax Expense" => AccountCodes.TaxExpense,
            "Tax Penalty Expense" => AccountCodes.TaxExpense,
            "VAT Adjustment" => AccountCodes.OutputTax,
            "Inventory Adjustment Gain" => AccountCodes.OtherIncome,
            "Inventory Adjustment Loss" => AccountCodes.InventoryAdjustment,
            "Damaged Inventory Expense" => AccountCodes.InventoryAdjustment,
            "Inventory Shrinkage Expense" => AccountCodes.InventoryAdjustment,
            "Inventory Write-off Expense" => AccountCodes.InventoryAdjustment,
            "Inventory Valuation Variance" => AccountCodes.InventoryAdjustment,
            "Gain on Asset Disposal" => AccountCodes.OtherIncome,
            "Loss on Asset Disposal" => AccountCodes.OperatingExpenses,
            "Payment Processing Fee" => AccountCodes.BankCharges,
            "Freight Inward" => AccountCodes.FreightInward,
            "Purchase Expense" => AccountCodes.OperatingExpenses,
            "General Expense" => AccountCodes.OperatingExpenses,
            "Rent Expense" => AccountCodes.OperatingExpenses,
            "Salary Expense" => AccountCodes.OperatingExpenses,
            "Electricity Expense" => AccountCodes.OperatingExpenses,
            "Internet Expense" => AccountCodes.OperatingExpenses,
            "Transportation Expense" => AccountCodes.OperatingExpenses,
            "Marketing Expense" => AccountCodes.OperatingExpenses,
            "Maintenance Expense" => AccountCodes.OperatingExpenses,
            "Office Supplies Expense" => AccountCodes.OperatingExpenses,
            "Interest Expense" => AccountCodes.InterestExpense,
            _ => definition.AccountType switch
            {
                AccountType.Asset => AccountCodes.Inventory,
                AccountType.Liability => AccountCodes.AccountsPayable,
                AccountType.Equity => AccountCodes.OwnersEquity,
                AccountType.Revenue => AccountCodes.SalesRevenue,
                AccountType.Expense => AccountCodes.OperatingExpenses,
                _ => AccountCodes.OperatingExpenses
            }
        };

    public static string LegacyDefaultAccountCode(AccountMappingDefinition definition) =>
        definition.DefaultAccountName switch
        {
            "Bank Account" or "Mobile Financial Services" => AccountCodes.Cash,
            "Stock in Transit" => AccountCodes.Inventory,
            "Delivery / Freight Revenue" => AccountCodes.SalesRevenue,
            "Interest Income" => AccountCodes.OperatingExpenses,
            "Purchase Discount" => AccountCodes.OperatingExpenses,
            "Purchase Discount Received" => AccountCodes.OtherIncome,
            "Purchase Returns" => AccountCodes.OperatingExpenses,
            "Purchase Rounding Adjustment" or "Rounding Adjustment" => AccountCodes.OperatingExpenses,
            "Freight Inward" => AccountCodes.Inventory,
            "Opening Balance Equity" => AccountCodes.OwnersEquity,
            "Goods Received Not Invoiced" => AccountCodes.SuspenseAccount,
            "Suspense Account" => AccountCodes.InventoryAdjustment,
            _ => DefaultAccountCode(definition)
        };
}
