# **Avancer IOMS – Complete Account Mapping Key List**

Below is the consolidated mapping catalogue for Avancer IOMS, including Inventory, POS, Sales, Purchase, Payments, Expenses, Tax, Banking and Fixed Assets.

The account names are suggested default names. Each company can map these keys to its own Chart of Accounts.

## **1. Sales**

| Mapping Key           | Default Account Name       | Account Type     |
| --------------------- | -------------------------- | ---------------- |
| SALES_REVENUE         | Product Sales Revenue      | Revenue          |
| SALES_DISCOUNT        | Sales Discount             | Revenue (Contra) |
| SALES_RETURN          | Sales Returns              | Revenue (Contra) |
| SALES_ALLOWANCE       | Sales Allowance            | Revenue (Contra) |
| ACCOUNTS_RECEIVABLE   | Accounts Receivable        | Asset            |
| SALES_TAX_PAYABLE     | Output VAT Payable         | Liability        |
| SALES_ROUNDING        | Sales Rounding Adjustment  | Expense / Income |
| SALES_FREIGHT_REVENUE | Delivery / Freight Revenue | Revenue          |
| CUSTOMER_ADVANCE      | Customer Advances          | Liability        |
| COGS                  | Cost of Goods Sold         | Expense          |
| INVENTORY             | Inventory Control Account  | Asset            |

## **2. Sales Returns**

| Mapping Key             | Default Account Name        | Account Type     |
| ----------------------- | --------------------------- | ---------------- |
| SALES_RETURN            | Sales Returns               | Revenue (Contra) |
| SALES_RETURN_TAX        | Output VAT Reversal         | Liability        |
| SALES_RETURN_RECEIVABLE | Accounts Receivable         | Asset            |
| SALES_RETURN_CASH       | Cash in Hand                | Asset            |
| SALES_RETURN_BANK       | Bank Account                | Asset            |
| SALES_RETURN_INVENTORY  | Inventory Control Account   | Asset            |
| SALES_RETURN_COGS       | Cost of Goods Sold Reversal | Expense          |
| SALES_RETURN_DAMAGE     | Damaged Inventory Expense   | Expense          |

## **3. Purchase**

| Mapping Key       | Default Account Name         | Account Type     |
| ----------------- | ---------------------------- | ---------------- |
| INVENTORY         | Inventory Control Account    | Asset            |
| ACCOUNTS_PAYABLE  | Accounts Payable             | Liability        |
| PURCHASE_EXPENSE  | Purchase Expense             | Expense          |
| PURCHASE_DISCOUNT | Purchase Discount            | Expense (Contra) |
| PURCHASE_RETURN   | Purchase Returns             | Expense (Contra) |
| PURCHASE_TAX      | Input VAT Receivable         | Asset            |
| PURCHASE_FREIGHT  | Freight Inward               | Asset / Expense  |
| PURCHASE_ROUNDING | Purchase Rounding Adjustment | Expense / Income |
| SUPPLIER_ADVANCE  | Supplier Advances            | Asset            |
| GRNI              | Goods Received Not Invoiced  | Liability        |

## **4. Purchase Returns**

| Mapping Key               | Default Account Name      | Account Type     |
| ------------------------- | ------------------------- | ---------------- |
| PURCHASE_RETURN           | Purchase Returns          | Expense (Contra) |
| PURCHASE_RETURN_TAX       | Input VAT Reversal        | Asset            |
| PURCHASE_RETURN_AP        | Accounts Payable          | Liability        |
| PURCHASE_RETURN_INVENTORY | Inventory Control Account | Asset            |
| PURCHASE_RETURN_CASH      | Cash in Hand              | Asset            |
| PURCHASE_RETURN_BANK      | Bank Account              | Asset            |

## **5. Customer Payments**

| Mapping Key               | Default Account Name      | Account Type     |
| ------------------------- | ------------------------- | ---------------- |
| CUSTOMER_PAYMENT_CASH     | Cash in Hand              | Asset            |
| CUSTOMER_PAYMENT_BANK     | Bank Account              | Asset            |
| CUSTOMER_PAYMENT_MOBILE   | Mobile Financial Services | Asset            |
| CUSTOMER_PAYMENT_AR       | Accounts Receivable       | Asset            |
| CUSTOMER_ADVANCE          | Customer Advances         | Liability        |
| CUSTOMER_PAYMENT_DISCOUNT | Cash Discount Allowed     | Expense          |
| CUSTOMER_PAYMENT_FEE      | Payment Processing Fee    | Expense          |
| CUSTOMER_PAYMENT_ROUNDING | Rounding Adjustment       | Expense / Income |

## **6. Supplier Payments**

| Mapping Key               | Default Account Name       | Account Type     |
| ------------------------- | -------------------------- | ---------------- |
| SUPPLIER_PAYMENT_CASH     | Cash in Hand               | Asset            |
| SUPPLIER_PAYMENT_BANK     | Bank Account               | Asset            |
| SUPPLIER_PAYMENT_AP       | Accounts Payable           | Liability        |
| SUPPLIER_ADVANCE          | Supplier Advances          | Asset            |
| SUPPLIER_PAYMENT_DISCOUNT | Purchase Discount Received | Income           |
| SUPPLIER_PAYMENT_FEE      | Bank Charges               | Expense          |
| SUPPLIER_PAYMENT_ROUNDING | Rounding Adjustment        | Expense / Income |

## **7. Expenses**

| Mapping Key          | Default Account Name    | Account Type |
| -------------------- | ----------------------- | ------------ |
| EXPENSE_DEFAULT      | General Expense         | Expense      |
| EXPENSE_RENT         | Rent Expense            | Expense      |
| EXPENSE_SALARY       | Salary Expense          | Expense      |
| EXPENSE_ELECTRICITY  | Electricity Expense     | Expense      |
| EXPENSE_INTERNET     | Internet Expense        | Expense      |
| EXPENSE_TRANSPORT    | Transportation Expense  | Expense      |
| EXPENSE_MARKETING    | Marketing Expense       | Expense      |
| EXPENSE_MAINTENANCE  | Maintenance Expense     | Expense      |
| EXPENSE_STATIONERY   | Office Supplies Expense | Expense      |
| EXPENSE_BANK_CHARGES | Bank Charges            | Expense      |
| EXPENSE_TAX          | Recoverable Input Tax   | Asset        |
| EXPENSE_PAYABLE      | Accounts Payable        | Liability    |
| EXPENSE_CASH         | Cash in Hand            | Asset        |
| EXPENSE_BANK         | Bank Account            | Asset        |

## **8. Inventory Adjustments**

| Mapping Key               | Default Account Name         | Account Type     |
| ------------------------- | ---------------------------- | ---------------- |
| INVENTORY                 | Inventory Control Account    | Asset            |
| COGS                      | Cost of Goods Sold           | Expense          |
| INVENTORY_ADJUSTMENT_GAIN | Inventory Adjustment Gain    | Income           |
| INVENTORY_ADJUSTMENT_LOSS | Inventory Adjustment Loss    | Expense          |
| INVENTORY_DAMAGE          | Damaged Inventory Expense    | Expense          |
| INVENTORY_SHRINKAGE       | Inventory Shrinkage Expense  | Expense          |
| INVENTORY_WRITEOFF        | Inventory Write-off Expense  | Expense          |
| STOCK_IN_TRANSIT          | Stock in Transit             | Asset            |
| GRNI                      | Goods Received Not Invoiced  | Liability        |
| INVENTORY_VARIANCE        | Inventory Valuation Variance | Expense / Income |

## **9. Tax**

| Mapping Key                | Default Account Name       | Account Type      |
| -------------------------- | -------------------------- | ----------------- |
| OUTPUT_VAT                 | Output VAT Payable         | Liability         |
| INPUT_VAT                  | Input VAT Receivable       | Asset             |
| VAT_ADJUSTMENT             | VAT Adjustment             | Asset / Liability |
| WITHHOLDING_TAX_PAYABLE    | Withholding Tax Payable    | Liability         |
| WITHHOLDING_TAX_RECEIVABLE | Withholding Tax Receivable | Asset             |
| TAX_EXPENSE                | Tax Expense                | Expense           |
| TAX_PENALTY                | Tax Penalty Expense        | Expense           |

## **10. Bank and Cash**

| Mapping Key            | Default Account Name   | Account Type |
| ---------------------- | ---------------------- | ------------ |
| CASH_DEFAULT           | Cash in Hand           | Asset        |
| BANK_DEFAULT           | Bank Account           | Asset        |
| CASH_OVERAGE           | Cash Over and Short    | Income       |
| CASH_SHORTAGE          | Cash Over and Short    | Expense      |
| BANK_TRANSFER_CLEARING | Bank Transfer Clearing | Asset        |
| BANK_CHARGES           | Bank Charges           | Expense      |
| BANK_INTEREST_INCOME   | Interest Income        | Revenue      |
| BANK_INTEREST_EXPENSE  | Interest Expense       | Expense      |

## **11. Fixed Assets**

| Mapping Key              | Default Account Name     | Account Type   |
| ------------------------ | ------------------------ | -------------- |
| FIXED_ASSET              | Fixed Assets             | Asset          |
| ACCUMULATED_DEPRECIATION | Accumulated Depreciation | Asset (Contra) |
| DEPRECIATION_EXPENSE     | Depreciation Expense     | Expense        |
| ASSET_DISPOSAL_GAIN      | Gain on Asset Disposal   | Income         |
| ASSET_DISPOSAL_LOSS      | Loss on Asset Disposal   | Expense        |

## **12. Opening Balances and Equity**

| Mapping Key            | Default Account Name   | Account Type    |
| ---------------------- | ---------------------- | --------------- |
| OWNER_CAPITAL          | Owner's Capital        | Equity          |
| RETAINED_EARNINGS      | Retained Earnings      | Equity          |
| OPENING_BALANCE_EQUITY | Opening Balance Equity | Equity          |
| CURRENT_YEAR_EARNINGS  | Current Year Earnings  | Equity          |
| DRAWINGS               | Owner's Drawings       | Equity (Contra) |
| DIVIDENDS              | Dividends              | Equity (Contra) |

## **13. Foreign Currency and Rounding**

| Mapping Key           | Default Account Name  | Account Type      |
| --------------------- | --------------------- | ----------------- |
| ROUNDING_GAIN         | Rounding Gain         | Income            |
| ROUNDING_LOSS         | Rounding Loss         | Expense           |
| FOREIGN_EXCHANGE_GAIN | Foreign Exchange Gain | Income            |
| FOREIGN_EXCHANGE_LOSS | Foreign Exchange Loss | Expense           |
| SUSPENSE_ACCOUNT      | Suspense Account      | Asset / Liability |

## **14. Consolidated mapping catalogue for database seeding**

For your system-wide `AccountMappingDefinition` table, I recommend these fields:

| Field              | Purpose                          |
| ------------------ | -------------------------------- |
| TransactionType    | SALES, PURCHASE, INVENTORY, etc. |
| MappingKey         | Unique mapping identifier        |
| DisplayName        | User-friendly label              |
| DefaultAccountName | Suggested account name           |
| AccountType        | Expected account type            |
| IsRequired         | Mandatory mapping                |
| IsSystemMapping    | System-controlled mapping        |
| IsActive           | Available for configuration      |

**Important implementation note:** The same mapping key may appear under multiple transaction types, such as `INVENTORY` or `SALES_RETURN`. Therefore, enforce uniqueness on `(TransactionType, MappingKey)`, not `MappingKey` alone.

Also, some mappings above are alternative payment methods or optional workflows. Do not create separate mandatory mappings for every payment channel if the company can select its cash/bank deposit account directly on the payment form.

For Avancer IOMS, I recommend using this catalogue as the master seed data and allowing each company to configure its actual `AccountId` against the definitions.
