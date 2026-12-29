using System.Security.Claims;

namespace TradeFlow.Shared.Constants;

public static class AppConstants
{
    public const string DefaultTenantId = "00000000-0000-0000-0000-000000000001";
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
    public const int MaxExportRows = 10000;
}

public static class Roles
{
    /// <summary>Platform-wide administrator with access to every tenant and system feature.</summary>
    public const string SystemAdmin = "SystemAdmin";

    /// <summary>Platform-wide administrator with access to every tenant and system feature.</summary>
    public const string SuperAdmin = "SuperAdmin";
    public const string SystemManager = "Manager";
    public const string SystemFinanceManager = "FinanceManager";

    /// <summary>
    /// Administrator of a single tenant/workspace. Created automatically for the first user
    /// who registers a workspace.
    /// </summary>
    public const string TenantAdmin = "TenantAdmin";
    public const string TenantManager = "TenantManager";
    public const string AccountManager = "AccountManager";    
    public const string SalesManager = "SalesManager";
    public const string SalesStaff = "SalesStaff";
    public const string PurchasingManager = "PurchasingManager";
    public const string PurchasingStaff = "PurchasingStaff";
    public const string WarehouseManager = "WarehouseManager";
    public const string Staff = "Staff";
    public const string Viewer = "Viewer";

    public static readonly string[] All =
    [
        SystemAdmin, SuperAdmin, TenantAdmin,
        SystemManager, SystemFinanceManager, SalesManager, SalesStaff, Staff, AccountManager,
        PurchasingManager, PurchasingStaff, WarehouseManager, Viewer
    ];

    /// <summary>Roles that grant platform-wide access across every tenant.</summary>
    public static readonly string[] PlatformAdministrators = [SystemAdmin, SuperAdmin];
    /// <summary>Roles a platform administrator can assign when creating a user.</summary>
    public static readonly string[] PlatformManagedRoles = [SystemManager, SystemFinanceManager];


    /// <summary>Roles a tenant administrator can assign to users in their own tenant.</summary> 
    public static readonly string[] TenantAdministrativeRoles = [TenantAdmin, TenantManager];
    public static readonly string[] TenantManagedRoles = [SalesManager, SalesStaff, Staff, AccountManager];

    /// <summary>Roles scoped to a single tenant; they can only see their own tenant's data.</summary>
    public static readonly string[] TenantScopedRoles =
    [
        TenantAdmin,TenantManager,AccountManager, SalesManager,SalesStaff, PurchasingManager, PurchasingStaff, WarehouseManager,  Viewer
    ];

    /// <summary>Roles assigned to users of the platform (base) tenant.</summary>
    public static readonly string[] PlatformRelatedRoles =
    [
        SystemAdmin, SuperAdmin, SystemManager, SystemFinanceManager
    ];

    /// <summary>Roles assigned to users of a customer tenant.</summary>
    public static readonly string[] TenantRelatedRoles =
    [
        TenantAdmin, TenantManager,AccountManager, SalesManager, SalesStaff,
        PurchasingManager, PurchasingStaff, WarehouseManager, Staff,  Viewer
    ];

    public static bool IsPlatformAdmin(ClaimsPrincipal? principal)
        => principal?.IsInRole(SystemAdmin) == true || principal?.IsInRole(SuperAdmin) == true;

    public static bool IsTenantAdmin(ClaimsPrincipal? principal)
        => principal?.IsInRole(TenantAdmin) == true;
}

public static class AuthorizationPolicies
{
    /// <summary>System administration: users, roles, audit logs, privacy and archival tools.</summary>
    public const string Administrator = "Administrator";

    /// <summary>Platform administration: roles and other cross-tenant settings.</summary>
    public const string PlatformAdministrator = "PlatformAdministrator";

    /// <summary>Day-to-day operational management: reports, approvals, configuration.</summary>
    public const string Manager = "Manager";
}

public static class AccountCodes
{
    public const string Cash = "1000";
    public const string Bank = "1010";
    public const string MobileWallet = "1020";
    public const string AccountsReceivable = "1100";
    public const string Inventory = "1200";
    public const string StockInTransit = "1210";
    public const string FreightInward = "1220";
    public const string SuspenseAccount = "1290";
    public const string InputTax = "1300";
    public const string WithholdingTaxReceivable = "1310";
    public const string SupplierAdvance = "1400";
    public const string FixedAssets = "1500";
    public const string AccumulatedDepreciation = "1510";
    public const string AccountsPayable = "2000";
    public const string CustomerAdvance = "2100";
    public const string OutputTax = "2200";
    public const string WithholdingTaxPayable = "2210";
    public const string Grni = "2300";
    public const string AccruedExpenses = "2310";
    public const string OwnersEquity = "3000";
    public const string RetainedEarnings = "3100";
    public const string OpeningBalanceEquity = "3200";
    public const string SalesRevenue = "4000";
    public const string FreightRevenue = "4010";
    public const string SalesReturns = "4100";
    public const string OtherIncome = "4200";
    public const string PurchaseDiscountReceived = "4210";
    public const string PurchaseReturns = "4220";
    public const string CostOfGoodsSold = "5000";
    public const string OperatingExpenses = "5100";
    public const string InventoryAdjustment = "5200";
    public const string BankCharges = "5300";
    public const string TaxExpense = "5400";
    public const string PurchaseRoundingAdjustment = "5410";
    public const string DepreciationExpense = "5500";
    public const string InterestExpense = "5600";
    public const string ExchangeGainLoss = "6000";
}

public static class DocumentTypes
{
    public const string SalesOrder = "SalesOrder";
    public const string PurchaseOrder = "PurchaseOrder";
    public const string SalesQuote = "SalesQuote";
    public const string Invoice = "Invoice";
    public const string DeliveryNote = "DeliveryNote";
    public const string CreditNote = "CreditNote";
    public const string DebitNote = "DebitNote";
    public const string PurchaseReturn = "PurchaseReturn";
}
