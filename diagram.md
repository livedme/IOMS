# Chart of Accounts ↔ Sales / Purchase / Payment / Expenses

## The core relationship

The **Chart of Accounts (CoA)** never has a direct FK to Sales, Purchase, Payment or Expense. It is the *master ledger*. Transactions are **source documents**; each one **generates a double-entry `JournalEntry`**, and the bridge to the CoA is the **`JournalEntryLine.AccountId`**.

```
SalesInvoice / PurchaseBill / CustomerPayment / SupplierPayment / Expense
        │  generates (SourceType + SourceId)
        ▼
   JOURNAL_ENTRY ──< JOURNAL_ENTRY_LINE >── CHART_OF_ACCOUNT ──< ACCOUNT_MAPPING
        (1 header)        (N debit/credit)        (postable leaf)
```

Two extra tables make it work cleanly:

| Table | Role |
|---|---|
| `ACCOUNT_CATEGORY` | Classifies an account as Asset/Liability/Equity/Revenue/Expense + normal balance (Debit/Credit). Drives Trial Balance, P&L, Balance Sheet grouping. |
| `ACCOUNT_MAPPING` | **The glue.** `(TransactionType, MappingKey) → AccountId`. Lets the posting engine resolve "which AR account / tax account / COGS account" without hard-coding codes. Replaces the current `AccountCodes` constants. |

So the relation is: **CoA ⇄ transactions = always via `JournalEntryLine`**, and **`AccountMapping` tells each transaction type which CoA account to debit/credit**.

## Posting matrix (how each document touches the CoA)

| Source doc | Debit | Credit |
|---|---|---|
| **SalesInvoice** | AR (1100) *total*; COGS (5000) *cost* | Sales Revenue (4000) *net*; Tax Payable (2200) *tax*; Inventory (1200) *cost* |
| **PurchaseBill** | Inventory (1200) *net*; Input Tax (1300) | Accounts Payable (2000) *total* |
| **CustomerPayment** | Cash/Bank (1000) | Accounts Receivable (1100) |
| **SupplierPayment** | Accounts Payable (2000) | Cash/Bank (1000) |
| **Expense** | Expense account (5xxx) + Input Tax | Cash/Bank (1000) or Accounts Payable (2000) |

---

## Models (C#, aligned to `TradeFlow.Domain` conventions)

```csharp
// ───────────── Classification ─────────────
public enum AccountType { Asset, Liability, Equity, Revenue, Expense }
public enum NormalBalance { Debit, Credit }

public class AccountCategory : BaseEntity          // ACCOUNT_CATEGORY
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public AccountType AccountType { get; set; }
    public NormalBalance NormalBalance { get; set; }

    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}

// ───────────── Chart of Accounts ─────────────
public class Account : BaseEntity                  // CHART_OF_ACCOUNT
{
    public Guid AccountCategoryId { get; set; }
    public AccountCategory AccountCategory { get; set; } = null!;

    public Guid? ParentAccountId { get; set; }      // self-reference: parent_of
    public Account? ParentAccount { get; set; }
    public ICollection<Account> SubAccounts { get; set; } = new List<Account>();

    public string AccountCode { get; set; } = "";   // 1100, 4000...
    public string AccountName { get; set; } = "";
    public bool IsGroup { get; set; }               // header node → NOT postable
    public bool IsSystemAccount { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<AccountMapping> Mappings { get; set; } = new List<AccountMapping>();
    public ICollection<JournalEntryLine> JournalEntryLines { get; set; } = new List<JournalEntryLine>();
}

// ───────────── Posting glue ─────────────
public enum TransactionType
{
    SalesInvoice, PurchaseBill, CustomerPayment, SupplierPayment, Expense,
    Cogs, SalesReturn, PurchaseReturn, StockAdjustment, JournalVoucher
}

public class AccountMapping : BaseEntity           // ACCOUNT_MAPPING
{
    public TransactionType TransactionType { get; set; }
    public string MappingKey { get; set; } = "";    // "AR","Revenue","Tax","COGS","Cash","AP"...
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
```

```csharp
// ───────────── The ledger ─────────────
public class JournalEntry : BaseEntity             // JOURNAL_ENTRY
{
    public string JournalNumber { get; set; } = "";
    public DateTime JournalDate { get; set; } = DateTime.UtcNow;
    public TransactionType SourceType { get; set; } // which document
    public Guid? SourceId { get; set; }             // that document's Id
    public string? Description { get; set; }
    public bool IsAutoPosted { get; set; }
    public bool IsReversed { get; set; }
    public Guid? ReversalOfId { get; set; }
    public JournalEntry? ReversalOf { get; set; }

    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}

public class JournalEntryLine : BaseEntity         // JOURNAL_ENTRY_LINE
{
    public Guid JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;

    public Guid AccountId { get; set; }             // → Chart of Account
    public Account Account { get; set; } = null!;

    public string? Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }

    public Guid? CustomerId { get; set; }           // sub-ledger tagging
    public Guid? SupplierId { get; set; }
}
```

```csharp
// ───────────── Transactions (source docs) ─────────────
public class SalesInvoice : BaseEntity
{
    public Guid CustomerId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public DateTime InvoiceDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal DueAmount => TotalAmount - PaidAmount;
    public InvoiceStatus Status { get; set; }

    public ICollection<SalesInvoiceLine> Lines { get; set; } = new List<SalesInvoiceLine>();
    public ICollection<CustomerPaymentAllocation> Allocations { get; set; } = new List<CustomerPaymentAllocation>();
}

public class SalesInvoiceLine : BaseEntity
{
    public Guid SalesInvoiceId { get; set; }
    public SalesInvoice SalesInvoice { get; set; } = null!;
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}

public class CustomerPayment : BaseEntity
{
    public Guid CustomerId { get; set; }
    public string PaymentNumber { get; set; } = "";
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public Guid DepositAccountId { get; set; }      // → CoA cash/bank account
    public PaymentMethod PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public PaymentStatus Status { get; set; }

    public ICollection<CustomerPaymentAllocation> Allocations { get; set; } = new List<CustomerPaymentAllocation>();
}

public class CustomerPaymentAllocation : BaseEntity
{
    public Guid CustomerPaymentId { get; set; }
    public CustomerPayment CustomerPayment { get; set; } = null!;
    public Guid SalesInvoiceId { get; set; }
    public SalesInvoice SalesInvoice { get; set; } = null!;
    public decimal AllocatedAmount { get; set; }
}

public class PurchaseBill : BaseEntity
{
    public Guid SupplierId { get; set; }
    public string BillNumber { get; set; } = "";
    public DateTime BillDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal DueAmount => TotalAmount - PaidAmount;
    public InvoiceStatus Status { get; set; }

    public ICollection<PurchaseBillLine> Lines { get; set; } = new List<PurchaseBillLine>();
    public ICollection<SupplierPaymentAllocation> Allocations { get; set; } = new List<SupplierPaymentAllocation>();
}

public class PurchaseBillLine : BaseEntity
{
    public Guid PurchaseBillId { get; set; }
    public PurchaseBill PurchaseBill { get; set; } = null!;
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}

public class SupplierPayment : BaseEntity
{
    public Guid SupplierId { get; set; }
    public string PaymentNumber { get; set; } = "";
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public Guid PaymentAccountId { get; set; }      // → CoA cash/bank account
    public PaymentMethod PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public PaymentStatus Status { get; set; }

    public ICollection<SupplierPaymentAllocation> Allocations { get; set; } = new List<SupplierPaymentAllocation>();
}

public class SupplierPaymentAllocation : BaseEntity
{
    public Guid SupplierPaymentId { get; set; }
    public SupplierPayment SupplierPayment { get; set; } = null!;
    public Guid PurchaseBillId { get; set; }
    public PurchaseBill PurchaseBill { get; set; } = null!;
    public decimal AllocatedAmount { get; set; }
}

public class Expense : BaseEntity
{
    public string ExpenseNumber { get; set; } = "";
    public DateTime ExpenseDate { get; set; }
    public Guid ExpenseAccountId { get; set; }      // → CoA expense account
    public Account ExpenseAccount { get; set; } = null!;
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public Guid? SupplierId { get; set; }
    public InvoiceStatus Status { get; set; }
}
```

> **Current code already has the ledger half**: `Account` (`Account.cs:5`), `JournalEntry`/`JournalEntryLine`, plus `Invoice` (unifies Sales+Purchase via `InvoiceType`) and `Payment` (unifies receipt/payment via `PaymentType`). What is **missing** vs. the target schema is `AccountCategory`, `AccountMapping`, `Expense`, and payment *allocation* tables — and auto-posting is currently hard-coded via `AccountCodes` in `AccountingService.cs:59-101, 316-460` rather than resolved through `AccountMapping`.

---

## EDM / ER Diagram

```mermaid
erDiagram
    ACCOUNT_CATEGORY ||--o{ CHART_OF_ACCOUNT : classifies
    CHART_OF_ACCOUNT ||--o{ CHART_OF_ACCOUNT : "parent_of"
    CHART_OF_ACCOUNT ||--o{ ACCOUNT_MAPPING : "defaulted_by"
    CHART_OF_ACCOUNT ||--o{ JOURNAL_ENTRY_LINE : "posted_to"

    JOURNAL_ENTRY ||--|{ JOURNAL_ENTRY_LINE : contains

    SALES_INVOICE ||--|{ SALES_INVOICE_LINE : contains
    SALES_INVOICE ||--o{ CUSTOMER_PAYMENT_ALLOCATION : "settled_by"
    CUSTOMER_PAYMENT ||--|{ CUSTOMER_PAYMENT_ALLOCATION : allocates
    CUSTOMER_PAYMENT }o--|| CHART_OF_ACCOUNT : "deposits_to"

    PURCHASE_BILL ||--|{ PURCHASE_BILL_LINE : contains
    PURCHASE_BILL ||--o{ SUPPLIER_PAYMENT_ALLOCATION : "settled_by"
    SUPPLIER_PAYMENT ||--|{ SUPPLIER_PAYMENT_ALLOCATION : allocates
    SUPPLIER_PAYMENT }o--|| CHART_OF_ACCOUNT : "paid_from"

    EXPENSE }o--|| CHART_OF_ACCOUNT : "charged_to"

    SALES_INVOICE ||--o{ JOURNAL_ENTRY : generates
    PURCHASE_BILL ||--o{ JOURNAL_ENTRY : generates
    CUSTOMER_PAYMENT ||--o{ JOURNAL_ENTRY : generates
    SUPPLIER_PAYMENT ||--o{ JOURNAL_ENTRY : generates
    EXPENSE ||--o{ JOURNAL_ENTRY : generates

    ACCOUNT_CATEGORY {
        guid Id PK
        string Code
        string Name
        string AccountType
        string NormalBalance
    }
    CHART_OF_ACCOUNT {
        guid Id PK
        guid AccountCategoryId FK
        guid ParentAccountId FK
        string AccountCode
        string AccountName
        bool IsGroup
        bool IsSystemAccount
        bool IsActive
    }
    ACCOUNT_MAPPING {
        guid Id PK
        string TransactionType
        string MappingKey
        guid AccountId FK
        bool IsActive
    }
    JOURNAL_ENTRY {
        guid Id PK
        string JournalNumber
        date JournalDate
        string SourceType
        guid SourceId
        string Description
        bool IsAutoPosted
        bool IsReversed
    }
    JOURNAL_ENTRY_LINE {
        guid Id PK
        guid JournalEntryId FK
        guid AccountId FK
        string Description
        decimal Debit
        decimal Credit
        guid CustomerId
        guid SupplierId
    }
    SALES_INVOICE {
        guid Id PK
        guid CustomerId
        string InvoiceNumber
        date InvoiceDate
        decimal SubTotal
        decimal DiscountAmount
        decimal TaxAmount
        decimal TotalAmount
        decimal PaidAmount
        decimal DueAmount
        string Status
    }
    SALES_INVOICE_LINE {
        guid Id PK
        guid SalesInvoiceId FK
        guid ProductId
        decimal Quantity
        decimal UnitPrice
        decimal DiscountAmount
        decimal TaxAmount
        decimal LineTotal
    }
    CUSTOMER_PAYMENT {
        guid Id PK
        guid CustomerId
        string PaymentNumber
        date PaymentDate
        decimal Amount
        guid DepositAccountId FK
        string PaymentMethod
        string ReferenceNumber
        string Status
    }
    CUSTOMER_PAYMENT_ALLOCATION {
        guid Id PK
        guid CustomerPaymentId FK
        guid SalesInvoiceId FK
        decimal AllocatedAmount
    }
    PURCHASE_BILL {
        guid Id PK
        guid SupplierId
        string BillNumber
        date BillDate
        decimal SubTotal
        decimal DiscountAmount
        decimal TaxAmount
        decimal TotalAmount
        decimal PaidAmount
        decimal DueAmount
        string Status
    }
    PURCHASE_BILL_LINE {
        guid Id PK
        guid PurchaseBillId FK
        guid ProductId
        decimal Quantity
        decimal UnitCost
        decimal TaxAmount
        decimal LineTotal
    }
    SUPPLIER_PAYMENT {
        guid Id PK
        guid SupplierId
        string PaymentNumber
        date PaymentDate
        decimal Amount
        guid PaymentAccountId FK
        string PaymentMethod
        string ReferenceNumber
        string Status
    }
    SUPPLIER_PAYMENT_ALLOCATION {
        guid Id PK
        guid SupplierPaymentId FK
        guid PurchaseBillId FK
        decimal AllocatedAmount
    }
    EXPENSE {
        guid Id PK
        string ExpenseNumber
        date ExpenseDate
        guid ExpenseAccountId FK
        string Description
        decimal Amount
        decimal TaxAmount
        guid SupplierId
        string Status
    }
```

### How to read the diagram

1. **`ACCOUNT_CATEGORY → CHART_OF_ACCOUNT → CHART_OF_ACCOUNT`** — the CoA tree. Category gives the P&L/BS bucket; the self-reference gives parent/child roll-up. Only *leaf* accounts (`IsGroup = false`) should receive journal lines.
2. **`ACCOUNT_MAPPING`** — a configuration map: "for `SalesInvoice` + key `AR`, use account X." The posting engine reads this instead of hard-coded `AccountCodes`.
3. **Source docs → `JOURNAL_ENTRY`** — one logical entry per business event; `SourceType`+`SourceId` link it back to the invoice/bill/payment/expense. `IsReversed`/`ReversalOfId` gives an immutable audit trail.
4. **`JOURNAL_ENTRY_LINE → CHART_OF_ACCOUNT`** — the *only* place CoA touches transactions. Every line is one debit **or** one credit; total debits must equal total credits per entry.
5. **Allocation tables** — decouple a payment from the invoices/bills it settles (one payment can clear many invoices; one invoice can be paid by many payments), which is what makes AR/AP aging and customer statements correct.
