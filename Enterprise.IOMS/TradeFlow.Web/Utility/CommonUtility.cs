using TradeFlow.Domain.Enums;
using MudBlazor;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.RegularExpressions;

namespace TradeFlow.Web.Utility
{
    public class CommonUtility
    {
      
        public static Color GetStatusColor(OrderStatus status) => status switch
        {
            OrderStatus.Pending => Color.Default,
            OrderStatus.Approved => Color.Info,
            OrderStatus.Sold => Color.Success,
            OrderStatus.Packed => Color.Secondary,
            OrderStatus.Shipped => Color.Primary,
            OrderStatus.PartiallyShipped => Color.Info,
            OrderStatus.Delivered => Color.Warning,
            OrderStatus.Cancelled => Color.Error,
            _ => Color.Default
        }; 
         public static  Color GetStatusColor(DataSubjectRequestStatus s) => s switch
        {
            DataSubjectRequestStatus.Pending => Color.Warning,
            DataSubjectRequestStatus.InProgress => Color.Info,
            DataSubjectRequestStatus.Completed => Color.Success,
            DataSubjectRequestStatus.Cancelled => Color.Error,
            _ => Color.Default
        };

         public static  Color GetColor(ApprovalDecision d) => d switch
        {
            ApprovalDecision.Pending => Color.Warning,
            ApprovalDecision.Approved => Color.Success,
            ApprovalDecision.Rejected => Color.Error,
            ApprovalDecision.Escalated => Color.Info,
            _ => Color.Default
        };
         public static  Color GetStatusColor(string status) => status switch
        {
            "Pending" or "Draft" => Color.Default,
            "Confirmed" or "Submitted" or "Approved" => Color.Info,
            "Processing" or "Shipped" or "Received" or "PartiallyReceived" => Color.Warning,
            "Delivered" or "Completed" or "Invoiced" => Color.Success,
            "Cancelled" or "Rejected" => Color.Error,
            _ => Color.Default
        };

         public static  Color GetColor(StocktakeStatus s) => s switch
        {
            StocktakeStatus.Draft => Color.Default,
            StocktakeStatus.InProgress => Color.Info,
            StocktakeStatus.PendingApproval => Color.Warning,
            StocktakeStatus.Approved => Color.Success,
            _ => Color.Error
        };
         public static  Color GetStatusColor(PurchaseOrderStatus status) => status switch
        {
            PurchaseOrderStatus.Draft => Color.Default,
            PurchaseOrderStatus.Approved => Color.Info,
            PurchaseOrderStatus.Submitted => Color.Primary,
            PurchaseOrderStatus.PartiallyReceived => Color.Warning,
            PurchaseOrderStatus.Received => Color.Success,
            PurchaseOrderStatus.Closed => Color.Dark,
            PurchaseOrderStatus.Cancelled => Color.Error,
            _ => Color.Default
        };

        public static Color GetStatusColor(SalesReturnStatus status) => status switch
        {
            SalesReturnStatus.Draft => Color.Default,
            SalesReturnStatus.Approved => Color.Info,
            SalesReturnStatus.Received => Color.Warning,
            SalesReturnStatus.Completed => Color.Success,
            SalesReturnStatus.Cancelled => Color.Error,
            _ => Color.Default
        };

        public static Color GetStatusColor(PurchaseReturnStatus status) => status switch
        {
            PurchaseReturnStatus.Draft => Color.Default,
            PurchaseReturnStatus.Approved => Color.Info,
            PurchaseReturnStatus.Shipped => Color.Warning,
            PurchaseReturnStatus.Completed => Color.Success,
            PurchaseReturnStatus.Cancelled => Color.Error,
            _ => Color.Default
        };

        public static Color GetStatusColor(StockTransferStatus status) => status switch
        {
            StockTransferStatus.Draft => Color.Default,
            StockTransferStatus.Completed => Color.Success,
            StockTransferStatus.Cancelled => Color.Error,
            _ => Color.Default
        };

        public static Color GetStatusColor(QuoteStatus status) => status switch
        {
            QuoteStatus.Draft => Color.Default,
            QuoteStatus.Sent => Color.Info,
            QuoteStatus.Accepted => Color.Success,
            QuoteStatus.Rejected => Color.Error,
            QuoteStatus.Expired => Color.Warning,
            QuoteStatus.Converted => Color.Primary,
            _ => Color.Default
        };

         public static  Color GetStatusColor(RfqStatus s) => s switch
        {
            RfqStatus.Draft => Color.Default,
            RfqStatus.Sent => Color.Info,
            RfqStatus.Received => Color.Warning,
            RfqStatus.Awarded => Color.Success,
            RfqStatus.Closed => Color.Dark,
            _ => Color.Error
        };        
         public static  Color GetTypeColor(string type) => type switch
        {
            "Product" => Color.Primary,
            "Customer" => Color.Success,
            "Supplier" => Color.Info,
            "SalesOrder" => Color.Warning,
            "PurchaseOrder" => Color.Secondary,
            "Invoice" => Color.Error,
            _ => Color.Default
        };
         public static  Color GetColor(ShipmentStatus s) => s switch
        {
            ShipmentStatus.Pending => Color.Default,
            ShipmentStatus.InTransit => Color.Info,
            ShipmentStatus.Delivered => Color.Success,
            ShipmentStatus.Failed => Color.Error,
            ShipmentStatus.Returned => Color.Warning,
            _ => Color.Default
        };
        public static Color GetStatusColor(InvoiceStatus status) => status switch
        {
            InvoiceStatus.Draft => Color.Default,
            InvoiceStatus.Sent => Color.Info,
            InvoiceStatus.PartiallyPaid => Color.Warning,
            InvoiceStatus.Paid => Color.Success,
            InvoiceStatus.Overdue => Color.Error,
            InvoiceStatus.Cancelled => Color.Error,
            _ => Color.Default
        };


        public static string GetDisplayName(Enum enumValue)
        {
            var member = enumValue.GetType()
                                  .GetMember(enumValue.ToString())
                                  .FirstOrDefault();

            var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();

            return displayAttribute?.Name ?? enumValue.ToString();
        }

        public static Color GetStatusColor(ItemStatus status) => status switch
        {
            ItemStatus.Active => Color.Success,
            ItemStatus.Inactive => Color.Info,
            ItemStatus.Discontinued => Color.Warning,
            ItemStatus.Paused => Color.Default,
            _ => Color.Default
        }; 
        public static Color GetStatusColor(bool status) => status switch
        {
            true => Color.Success,
            false => Color.Error
        }; 
        public static string GetStatusText(bool status) => status switch
        {
            true => "Active",
            false => "In-active"
        };
        public static string GetTypePill(AccountType t) => t switch
        {
            AccountType.Asset => "tm-pill tm-pill-teal",
            AccountType.Liability => "tm-pill tm-pill-red",
            AccountType.Equity => "tm-pill tm-pill-purple",
            AccountType.Revenue => "tm-pill tm-pill-green",
            AccountType.Expense => "tm-pill tm-pill-amber",
            _ => "tm-pill tm-pill-blue"
        };

        public static string StatusPill(CreditNoteStatus s) => s switch
        {
            CreditNoteStatus.Draft => "tm-pill tm-pill-amber",
            CreditNoteStatus.Approved => "tm-pill tm-pill-green",
            CreditNoteStatus.Applied => "tm-pill tm-pill-blue",
            CreditNoteStatus.Cancelled => "tm-pill tm-pill-red",
            _ => "tm-pill tm-pill-gray"
        };

        public static string StatusPill(DebitNoteStatus s) => s switch
        {
            DebitNoteStatus.Draft => "tm-pill tm-pill-amber",
            DebitNoteStatus.Approved => "tm-pill tm-pill-green",
            DebitNoteStatus.Applied => "tm-pill tm-pill-blue",
            DebitNoteStatus.Cancelled => "tm-pill tm-pill-red",
            _ => "tm-pill tm-pill-gray"
        };
        public static Color GetNoteStatusColor(string status) => status switch
        {
            "Approved" => Color.Success,
            "Applied" => Color.Info,
            "Cancelled" => Color.Error,
            _ => Color.Default
        };
        public static string FormatRole(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return string.Empty;

            return Regex.Replace(role.Trim(), "(?<=[a-z])(?=[A-Z])", " ");
        }

        public static string FormatStatus(string status) => status switch
        {
            "InActive" or "Inactive" => "Inactive",
            "PastDue" => "Past due",
            _ => status
        };

        public static Color StatusColor(string status) => status switch
        {
            "Active" => Color.Success,
            "Trial" => Color.Info,
            "Pending" or "PastDue" or "Inactive" or "InActive" => Color.Warning,
            "Expired" or "Suspended" or "Revoked" or "Cancelled" or "Deleted" => Color.Error,
            _ => Color.Default
        };

    }
}
