namespace TradeFlow.Shared.Constants;

public static class AccountMappingKeys
{
    // Sales
    public const string SalesRevenue = "SALES_REVENUE";
    public const string SalesDiscount = "SALES_DISCOUNT";
    public const string SalesReturn = "SALES_RETURN";
    public const string SalesAllowance = "SALES_ALLOWANCE";
    public const string AccountsReceivable = "ACCOUNTS_RECEIVABLE";
    public const string SalesTaxPayable = "SALES_TAX_PAYABLE";
    public const string SalesRounding = "SALES_ROUNDING";
    public const string SalesFreightRevenue = "SALES_FREIGHT_REVENUE";
    public const string CustomerAdvance = "CUSTOMER_ADVANCE";
    public const string Cogs = "COGS";
    public const string Inventory = "INVENTORY";

    // Sales returns
    public const string SalesReturnTax = "SALES_RETURN_TAX";
    public const string SalesReturnReceivable = "SALES_RETURN_RECEIVABLE";
    public const string SalesReturnCash = "SALES_RETURN_CASH";
    public const string SalesReturnBank = "SALES_RETURN_BANK";
    public const string SalesReturnInventory = "SALES_RETURN_INVENTORY";
    public const string SalesReturnCogs = "SALES_RETURN_COGS";
    public const string SalesReturnDamage = "SALES_RETURN_DAMAGE";

    // Purchase
    public const string AccountsPayable = "ACCOUNTS_PAYABLE";
    public const string PurchaseExpense = "PURCHASE_EXPENSE";
    public const string PurchaseDiscount = "PURCHASE_DISCOUNT";
    public const string PurchaseReturn = "PURCHASE_RETURN";
    public const string PurchaseTax = "PURCHASE_TAX";
    public const string PurchaseFreight = "PURCHASE_FREIGHT";
    public const string PurchaseRounding = "PURCHASE_ROUNDING";
    public const string SupplierAdvance = "SUPPLIER_ADVANCE";
    public const string Grni = "GRNI";

    // Purchase returns
    public const string PurchaseReturnTax = "PURCHASE_RETURN_TAX";
    public const string PurchaseReturnAp = "PURCHASE_RETURN_AP";
    public const string PurchaseReturnInventory = "PURCHASE_RETURN_INVENTORY";
    public const string PurchaseReturnCash = "PURCHASE_RETURN_CASH";
    public const string PurchaseReturnBank = "PURCHASE_RETURN_BANK";

    // Customer payments
    public const string CustomerPaymentCash = "CUSTOMER_PAYMENT_CASH";
    public const string CustomerPaymentBank = "CUSTOMER_PAYMENT_BANK";
    public const string CustomerPaymentMobile = "CUSTOMER_PAYMENT_MOBILE";
    public const string CustomerPaymentAr = "CUSTOMER_PAYMENT_AR";
    public const string CustomerPaymentDiscount = "CUSTOMER_PAYMENT_DISCOUNT";
    public const string CustomerPaymentFee = "CUSTOMER_PAYMENT_FEE";
    public const string CustomerPaymentRounding = "CUSTOMER_PAYMENT_ROUNDING";

    // Supplier payments
    public const string SupplierPaymentCash = "SUPPLIER_PAYMENT_CASH";
    public const string SupplierPaymentBank = "SUPPLIER_PAYMENT_BANK";
    public const string SupplierPaymentMobile = "SUPPLIER_PAYMENT_MOBILE";
    public const string SupplierPaymentAp = "SUPPLIER_PAYMENT_AP";
    public const string SupplierPaymentDiscount = "SUPPLIER_PAYMENT_DISCOUNT";
    public const string SupplierPaymentFee = "SUPPLIER_PAYMENT_FEE";
    public const string SupplierPaymentRounding = "SUPPLIER_PAYMENT_ROUNDING";
    public const string SupplierPaymentWithholdingTax = "SUPPLIER_PAYMENT_WITHHOLDING_TAX";

    // Expenses
    public const string ExpenseDefault = "EXPENSE_DEFAULT";
    public const string ExpenseRent = "EXPENSE_RENT";
    public const string ExpenseSalary = "EXPENSE_SALARY";
    public const string ExpenseElectricity = "EXPENSE_ELECTRICITY";
    public const string ExpenseInternet = "EXPENSE_INTERNET";
    public const string ExpenseTransport = "EXPENSE_TRANSPORT";
    public const string ExpenseMarketing = "EXPENSE_MARKETING";
    public const string ExpenseMaintenance = "EXPENSE_MAINTENANCE";
    public const string ExpenseStationery = "EXPENSE_STATIONERY";
    public const string ExpenseBankCharges = "EXPENSE_BANK_CHARGES";
    public const string ExpenseTax = "EXPENSE_TAX";
    public const string ExpensePayable = "EXPENSE_PAYABLE";
    public const string ExpenseCash = "EXPENSE_CASH";
    public const string ExpenseBank = "EXPENSE_BANK";

    // Inventory adjustments
    public const string InventoryAdjustmentGain = "INVENTORY_ADJUSTMENT_GAIN";
    public const string InventoryAdjustmentLoss = "INVENTORY_ADJUSTMENT_LOSS";
    public const string InventoryDamage = "INVENTORY_DAMAGE";
    public const string InventoryShrinkage = "INVENTORY_SHRINKAGE";
    public const string InventoryWriteoff = "INVENTORY_WRITEOFF";
    public const string StockInTransit = "STOCK_IN_TRANSIT";
    public const string InventoryVariance = "INVENTORY_VARIANCE";

    // Tax
    public const string OutputVat = "OUTPUT_VAT";
    public const string InputVat = "INPUT_VAT";
    public const string VatAdjustment = "VAT_ADJUSTMENT";
    public const string WithholdingTaxPayable = "WITHHOLDING_TAX_PAYABLE";
    public const string WithholdingTaxReceivable = "WITHHOLDING_TAX_RECEIVABLE";
    public const string TaxExpense = "TAX_EXPENSE";
    public const string TaxPenalty = "TAX_PENALTY";

    // Bank and cash
    public const string CashDefault = "CASH_DEFAULT";
    public const string BankDefault = "BANK_DEFAULT";
    public const string CashOverage = "CASH_OVERAGE";
    public const string CashShortage = "CASH_SHORTAGE";
    public const string BankTransferClearing = "BANK_TRANSFER_CLEARING";
    public const string BankCharges = "BANK_CHARGES";
    public const string BankInterestIncome = "BANK_INTEREST_INCOME";
    public const string BankInterestExpense = "BANK_INTEREST_EXPENSE";

    // Fixed assets
    public const string FixedAsset = "FIXED_ASSET";
    public const string AccumulatedDepreciation = "ACCUMULATED_DEPRECIATION";
    public const string DepreciationExpense = "DEPRECIATION_EXPENSE";
    public const string AssetDisposalGain = "ASSET_DISPOSAL_GAIN";
    public const string AssetDisposalLoss = "ASSET_DISPOSAL_LOSS";

    // Opening balances and equity
    public const string OwnerCapital = "OWNER_CAPITAL";
    public const string RetainedEarnings = "RETAINED_EARNINGS";
    public const string OpeningBalanceEquity = "OPENING_BALANCE_EQUITY";
    public const string CurrentYearEarnings = "CURRENT_YEAR_EARNINGS";
    public const string Drawings = "DRAWINGS";
    public const string Dividends = "DIVIDENDS";

    // Foreign currency and rounding
    public const string RoundingGain = "ROUNDING_GAIN";
    public const string RoundingLoss = "ROUNDING_LOSS";
    public const string ForeignExchangeGain = "FOREIGN_EXCHANGE_GAIN";
    public const string ForeignExchangeLoss = "FOREIGN_EXCHANGE_LOSS";
    public const string SuspenseAccount = "SUSPENSE_ACCOUNT";

    // Legacy keys kept for mappings created before the catalogue was introduced.
    public const string LegacyAr = "AR";
    public const string LegacyAp = "AP";
    public const string LegacyRevenue = "Revenue";
    public const string LegacyCash = "Cash";
    public const string LegacyExpense = "Expense";
    public const string LegacySalesReturns = "SalesReturns";
    public const string LegacyInventory = "Inventory";
}
