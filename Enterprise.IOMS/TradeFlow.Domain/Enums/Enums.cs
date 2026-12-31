using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TradeFlow.Domain.Enums
{

      //SystemAdmin, SuperAdmin, TenantAdmin,
        //SystemManager, SystemFinanceManager, SalesManager, SalesStaff, Staff, AccountManager,
        //PurchasingManager, PurchasingStaff, WarehouseManager, Viewer
    public enum RoleLevel
    {
        System = 0, //
        Admin = 1,              // Tenant Admin
        Manager = 2,            // Manager        
        Finance = 3,        // Expired but still accessible for a limited time
        Operation = 4,             // Currently active
        Staff = 5
    }
    public enum FeatureGroup
    {
        Dashboard = 0,
        Management = 1,
        Maintenance = 2,
        Accounting = 3,
        Reporting = 4,
        Administration = 5
    }
    public enum OrderStatus
    {
        Pending, Approved, Sold, Packed, Shipped, PartiallyShipped, Delivered, Cancelled
    }

    public enum PurchaseOrderStatus
    {
        Draft, Submitted, Approved, PartiallyReceived, Received, Closed, Cancelled
    }
    public enum TransactionType
    {
        SalesInvoice, PurchaseInvoice, CustomerPayment, SupplierPayment, SalesReturn, PurchaseReturn, Expense, CreditNote, DebitNote, JournalEntry
    }
    public enum JournalStatus
    {
        Draft, Posted, Imbalanced
    }
    public enum AccountType
    { 
        Group, Asset, Liability, Equity, Revenue, Expense
    }
    public enum NormalBalance
    {
        Debit, Credit
    }
    public enum StockTransferType
    {  
        Warehouse,
        Store
    }
    public enum StockMovementType
    {
        In, Out, Transfer, Adjustment, Return, WriteOff, KitAssembly, KitDisassembly
    }

    public enum PaymentMethod
    {
        Cash, BankTransfer, Check, CreditCard,Bkash, Nagad, Other
    }

    public enum QuoteStatus
    {
        Draft, Sent, Accepted, Rejected, Expired, Converted
    }

    public enum TaxType
    {
        VAT, GST, SalesTax, ServiceTax, Exempt
    }

    public enum DiscountType
    {
        [Display(Name = "%")]
        Percentage = 0,

        [Display(Name = "Fxd")]
        Fixed = 1
    }

    public enum CreditNoteStatus
    {
        Draft, Approved, Applied, Cancelled
    }

    public enum DebitNoteStatus
    {
        Draft, Approved, Applied, Cancelled
    }

    public enum ShipmentStatus
    {
        Pending, InTransit, Delivered, Failed, Returned
    }

    public enum StocktakeStatus
    {
        Draft, InProgress, PendingApproval, Approved, Cancelled
    }

    public enum PurchaseReturnStatus
    {
        Draft, Approved, Shipped, Completed, Cancelled
    }

    public enum SalesReturnStatus
    {
        Draft, Approved, Received, Completed, Cancelled
    }

    public enum StockTransferStatus
    {
        Draft, Completed, Cancelled
    }

    public enum RfqStatus
    {
        Draft, Sent, Received, Awarded, Closed, Cancelled
    }

    public enum ApprovalDecision
    {
        Pending, Approved, Rejected, Escalated
    }

    public enum NotificationChannel
    {
        InApp, Email, SMS
    }

    public enum CustomFieldType
    {
        Text, Number, Date, Dropdown, Checkbox, MultiSelect
    }

    public enum DataSubjectRequestType
    {
        Access, Erasure
    }

    public enum DataSubjectRequestStatus
    {
        Pending, InProgress, Completed, Cancelled
    }

    public enum LandedCostAllocMethod
    {
        ByValue, ByWeight, ByVolume, ByQuantity
    }

    public enum ProductCondition
    {
        New, Used, Refurbished, Remanufactured
    }

    public enum InvoiceType
    {
        Sales, Purchase
    }

    public enum InvoiceStatus
    {
        Draft, Sent, Paid, PartiallyPaid, Overdue, Cancelled
    }
    public enum ItemStatus
    {
        Active, Inactive, Discontinued, Paused
    }

    public enum PaymentStatus
    {
        Pending, Completed, Failed, Refunded
    }

    public enum PaymentType
    {
        Receipt, Payment
    }

    public enum ProductSerialStatus
    {
        Available,
        Reserved,
        Sold,
        InRepair,
        Returned,
        Damaged,
        Disposed
    }
    public enum StockFilter { InStock, LowStock, OutOfStock }
}