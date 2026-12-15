using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Accounting;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.Data;
using TradeFlow.Shared.Constants;
using TradeFlow.Shared.Helpers;

namespace TradeFlow.Infrastructure.Identity;

public static class SeedData
{
    private const int TenantTarget = 20;
    private const int ProductTarget = 5000;
    private const int CategoryTarget = 400;
    private const int BrandTarget = 200;
    private const int SalesOrderTarget = 20000;
    private const int PurchaseOrderTarget = 10000;

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Seeding runs outside an HTTP request/circuit: initialise the tenant context so audit
        // interception can stamp records with the default tenant.
        var tenantId = Guid.Parse(AppConstants.DefaultTenantId);
        scope.ServiceProvider.GetRequiredService<TradeFlow.Infrastructure.Services.TenantContext>()
            .Set(tenantId, "system");

        await context.Database.MigrateAsync();

        // The tenant-scoped administrator role used to be named "Admin". Rename it in place so
        // existing role assignments keep working, then remove any leftover duplicate.
        await MigrateLegacyAdminRoleAsync(roleManager, userManager);

        // Create roles
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Ensure default tenant exists
        if (!await context.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Id == tenantId))
        {
            context.Tenants.Add(new Tenant
            {
                Id = tenantId,
                CompanyCode = "main",
                CompanyName = "Main Company",
                TenantStatus = TenantStatus.Base,
                CreatedBy = "system"
            });
            await context.SaveChangesAsync();
        }

        // Create admin user
        var adminEmail = "admin@TradeFlowlocal";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator",
                Department = "IT",
                TenantId = tenantId,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, "Admin@123!");
            if (!result.Succeeded)
            {
                admin = null;
            }
        }

        if (admin != null)
        {
            // The built-in administrator is both the default tenant's owner and a platform
            // administrator, so it can reach every tenant and manage platform-level data.
            if (!await userManager.IsInRoleAsync(admin, Roles.TenantAdmin))
                await userManager.AddToRoleAsync(admin, Roles.TenantAdmin);

            if (!await userManager.IsInRoleAsync(admin, Roles.SystemAdmin))
                await userManager.AddToRoleAsync(admin, Roles.SystemAdmin);
        }

        // Seed test users across all roles
        await SeedUsersAsync(userManager, tenantId);

        // Seed Chart of Accounts (ensure every required system account exists)
        var existingAccountCodes = await context.ChartOfAccounts.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId).Select(a => a.Code).ToListAsync();
        var accountDefaults = new (string Code, string Name, AccountType Type, NormalBalance? Normal)[]
        {
            (AccountCodes.Cash, "Cash on Hand", AccountType.Asset, null),
            (AccountCodes.Bank, "Bank Account", AccountType.Asset, null),
            (AccountCodes.MobileWallet, "Mobile Wallet", AccountType.Asset, null),
            (AccountCodes.AccountsReceivable, "Accounts Receivable", AccountType.Asset, null),
            (AccountCodes.Inventory, "Inventory", AccountType.Asset, null),
            (AccountCodes.StockInTransit, "Stock in Transit", AccountType.Asset, null),
            (AccountCodes.FreightInward, "Freight Inward", AccountType.Asset, null),
            (AccountCodes.SuspenseAccount, "Suspense / Clearing", AccountType.Asset, null),
            (AccountCodes.InputTax, "Input VAT Receivable", AccountType.Asset, null),
            (AccountCodes.WithholdingTaxReceivable, "Withholding Tax Receivable", AccountType.Asset, null),
            (AccountCodes.SupplierAdvance, "Supplier Advances", AccountType.Asset, null),
            (AccountCodes.FixedAssets, "Fixed Assets", AccountType.Asset, null),
            (AccountCodes.AccumulatedDepreciation, "Accumulated Depreciation", AccountType.Asset, NormalBalance.Credit),
            (AccountCodes.AccountsPayable, "Accounts Payable", AccountType.Liability, null),
            (AccountCodes.CustomerAdvance, "Customer Advances", AccountType.Liability, null),
            (AccountCodes.OutputTax, "Output VAT Payable", AccountType.Liability, null),
            (AccountCodes.WithholdingTaxPayable, "Withholding Tax Payable", AccountType.Liability, null),
            (AccountCodes.Grni, "Goods Received Not Invoiced", AccountType.Liability, null),
            (AccountCodes.AccruedExpenses, "Accrued Expenses / Expense Payable", AccountType.Liability, null),
            (AccountCodes.OwnersEquity, "Owner's Capital", AccountType.Equity, null),
            (AccountCodes.RetainedEarnings, "Retained Earnings", AccountType.Equity, null),
            (AccountCodes.OpeningBalanceEquity, "Opening Balance Equity", AccountType.Equity, null),
            (AccountCodes.SalesRevenue, "Sales Revenue", AccountType.Revenue, null),
            (AccountCodes.FreightRevenue, "Freight/Delivery Revenue", AccountType.Revenue, null),
            (AccountCodes.SalesReturns, "Sales Returns & Allowances", AccountType.Revenue, NormalBalance.Debit),
            (AccountCodes.OtherIncome, "Other Income", AccountType.Revenue, null),
            (AccountCodes.PurchaseDiscountReceived, "Purchase Discounts Received", AccountType.Revenue, null),
            (AccountCodes.PurchaseReturns, "Purchase Returns & Allowances", AccountType.Expense, NormalBalance.Credit),
            (AccountCodes.CostOfGoodsSold, "Cost of Goods Sold", AccountType.Expense, null),
            (AccountCodes.OperatingExpenses, "Operating Expenses", AccountType.Expense, null),
            (AccountCodes.InventoryAdjustment, "Inventory Adjustment / Shrinkage", AccountType.Expense, null),
            (AccountCodes.BankCharges, "Bank Charges & Payment Fees", AccountType.Expense, null),
            (AccountCodes.TaxExpense, "Tax Expense / Penalties", AccountType.Expense, null),
            (AccountCodes.PurchaseRoundingAdjustment, "Purchase Rounding Adjustment", AccountType.Expense, null),
            (AccountCodes.DepreciationExpense, "Depreciation Expense", AccountType.Expense, null),
            (AccountCodes.InterestExpense, "Interest Expense", AccountType.Expense, null),
            (AccountCodes.ExchangeGainLoss, "Exchange Gain/Loss", AccountType.Expense, null),
        };
        var missingAccounts = accountDefaults
            .Where(a => !existingAccountCodes.Contains(a.Code, StringComparer.OrdinalIgnoreCase))
            .Select(a => new ChartOfAccount
            {
                Code = a.Code,
                Name = a.Name,
                AccountType = a.Type,
                NormalBalance = a.Normal ?? (a.Type is AccountType.Asset or AccountType.Expense ? NormalBalance.Debit : NormalBalance.Credit),
                IsPostable = true,
                TenantId = tenantId,
                IsSystemAccount = true,
                CreatedBy = "system"
            })
            .ToList();
        if (missingAccounts.Count > 0)
            context.ChartOfAccounts.AddRange(missingAccounts);

        if (missingAccounts.Count > 0)
            await context.SaveChangesAsync();

        var tenantAccounts = await context.ChartOfAccounts.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId)
            .Select(a => new { a.Code, a.Id })
            .ToListAsync();
        var accountByCode = tenantAccounts
            .GroupBy(a => a.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

        var existingMappings = await context.AccountMappings.IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantId)
            .Select(m => new { m.TransactionType, m.MappingKey })
            .ToListAsync();
        var existingMappingKeys = existingMappings
            .Select(m => (m.TransactionType, Key: m.MappingKey.ToUpperInvariant()))
            .ToHashSet();

        foreach (var definition in AccountMappingCatalogue.All)
        {
            if (existingMappingKeys.Contains((definition.TransactionType, definition.MappingKey.ToUpperInvariant())))
                continue;

            if (!accountByCode.TryGetValue(AccountMappingCatalogue.DefaultAccountCode(definition), out var accountId))
                continue;

            context.AccountMappings.Add(new AccountMapping
            {
                TransactionType = definition.TransactionType,
                MappingKey = definition.MappingKey,
                ChartOfAccountId = accountId,
                TenantId = tenantId,
                IsActive = true,
                CreatedBy = "system"
            });
        }
        await context.SaveChangesAsync();

        // Seed default currency
        if (!await context.Currencies.IgnoreQueryFilters().AnyAsync(c => c.TenantId == tenantId))
        {
            context.Currencies.Add(new Currency
            {
                Code = "USD",
                Name = "US Dollar",
                Symbol = "$",
                DecimalPlaces = 2,
                IsBaseCurrency = true,
                TenantId = tenantId,
                CreatedBy = "system"
            });
        }

        // Seed default warehouse
        if (!await context.Warehouses.IgnoreQueryFilters().AnyAsync(w => w.TenantId == tenantId))
        {
            context.Warehouses.Add(new Warehouse
            {
                Name = "Main Warehouse",
                Code = "WH-001",
                Location = "Default Location",
                TenantId = tenantId,
                CreatedBy = "system"
            });
        }

        // Seed default category
        if (!await context.Categories.IgnoreQueryFilters().AnyAsync(c => c.TenantId == tenantId))
        {
            context.Categories.Add(new Category
            {
                Name = "General",
                Description = "Default product category",
                TenantId = tenantId,
                CreatedBy = "system"
            });
        }

        // Seed default UoM
        if (!await context.UnitsOfMeasure.IgnoreQueryFilters().AnyAsync(u => u.TenantId == tenantId))
        {
            context.UnitsOfMeasure.AddRange(
                new UnitOfMeasure { Name = "Each", Abbreviation = "ea", IsBaseUnit = true, TenantId = tenantId, CreatedBy = "system" },
                new UnitOfMeasure { Name = "Box", Abbreviation = "box", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" },
                new UnitOfMeasure { Name = "Carton", Abbreviation = "ctn", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" },
                new UnitOfMeasure { Name = "Kilogram", Abbreviation = "kg", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" },
                new UnitOfMeasure { Name = "Liter", Abbreviation = "L", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" }
            );
        }

        // Seed default tax jurisdiction & rate
        if (!await context.TaxJurisdictions.IgnoreQueryFilters().AnyAsync(t => t.TenantId == tenantId))
        {
            var jurisdiction = new TaxJurisdiction
            {
                Name = "Default",
                Code = "DEF",
                Country = "US",
                TenantId = tenantId,
                CreatedBy = "system"
            };
            context.TaxJurisdictions.Add(jurisdiction);
            await context.SaveChangesAsync();

            context.TaxRates.Add(new TaxRate
            {
                Name = "Standard VAT",
                Rate = 10m,
                TaxType = TaxType.VAT,
                TaxJurisdictionId = jurisdiction.Id,
                EffectiveFrom = new DateTime(2024, 1, 1),
                TenantId = tenantId,
                CreatedBy = "system"
            });
        }

        await context.SaveChangesAsync();

        // Seed dummy records in all major tables
        await SeedDummyDataAsync(context, tenantId);
    }


    public static async Task UpdateCOASeed(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Seeding runs outside an HTTP request/circuit: initialise the tenant context so audit
        // interception can stamp records with the default tenant.
        var tenantId = Guid.Parse(AppConstants.DefaultTenantId);
        scope.ServiceProvider.GetRequiredService<TradeFlow.Infrastructure.Services.TenantContext>()
            .Set(tenantId, "system");
   
        // Seed Chart of Accounts (ensure every required system account exists)
        var existingAccountCodes = await context.ChartOfAccounts.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId).Select(a => a.Code).ToListAsync();
        var accountDefaults = new (string Code, string Name, AccountType Type, NormalBalance? Normal)[]
        {
            (AccountCodes.Cash, "Cash on Hand", AccountType.Asset, null),
            (AccountCodes.Bank, "Bank Account", AccountType.Asset, null),
            (AccountCodes.MobileWallet, "Mobile Wallet", AccountType.Asset, null),
            (AccountCodes.AccountsReceivable, "Accounts Receivable", AccountType.Asset, null),
            (AccountCodes.Inventory, "Inventory", AccountType.Asset, null),
            (AccountCodes.StockInTransit, "Stock in Transit", AccountType.Asset, null),
            (AccountCodes.FreightInward, "Freight Inward", AccountType.Asset, null),
            (AccountCodes.SuspenseAccount, "Suspense / Clearing", AccountType.Asset, null),
            (AccountCodes.InputTax, "Input VAT Receivable", AccountType.Asset, null),
            (AccountCodes.WithholdingTaxReceivable, "Withholding Tax Receivable", AccountType.Asset, null),
            (AccountCodes.SupplierAdvance, "Supplier Advances", AccountType.Asset, null),
            (AccountCodes.FixedAssets, "Fixed Assets", AccountType.Asset, null),
            (AccountCodes.AccumulatedDepreciation, "Accumulated Depreciation", AccountType.Asset, NormalBalance.Credit),
            (AccountCodes.AccountsPayable, "Accounts Payable", AccountType.Liability, null),
            (AccountCodes.CustomerAdvance, "Customer Advances", AccountType.Liability, null),
            (AccountCodes.OutputTax, "Output VAT Payable", AccountType.Liability, null),
            (AccountCodes.WithholdingTaxPayable, "Withholding Tax Payable", AccountType.Liability, null),
            (AccountCodes.Grni, "Goods Received Not Invoiced", AccountType.Liability, null),
            (AccountCodes.AccruedExpenses, "Accrued Expenses / Expense Payable", AccountType.Liability, null),
            (AccountCodes.OwnersEquity, "Owner's Capital", AccountType.Equity, null),
            (AccountCodes.RetainedEarnings, "Retained Earnings", AccountType.Equity, null),
            (AccountCodes.OpeningBalanceEquity, "Opening Balance Equity", AccountType.Equity, null),
            (AccountCodes.SalesRevenue, "Sales Revenue", AccountType.Revenue, null),
            (AccountCodes.FreightRevenue, "Freight/Delivery Revenue", AccountType.Revenue, null),
            (AccountCodes.SalesReturns, "Sales Returns & Allowances", AccountType.Revenue, NormalBalance.Debit),
            (AccountCodes.OtherIncome, "Other Income", AccountType.Revenue, null),
            (AccountCodes.PurchaseDiscountReceived, "Purchase Discounts Received", AccountType.Revenue, null),
            (AccountCodes.PurchaseReturns, "Purchase Returns & Allowances", AccountType.Expense, NormalBalance.Credit),
            (AccountCodes.CostOfGoodsSold, "Cost of Goods Sold", AccountType.Expense, null),
            (AccountCodes.OperatingExpenses, "Operating Expenses", AccountType.Expense, null),
            (AccountCodes.InventoryAdjustment, "Inventory Adjustment / Shrinkage", AccountType.Expense, null),
            (AccountCodes.BankCharges, "Bank Charges & Payment Fees", AccountType.Expense, null),
            (AccountCodes.TaxExpense, "Tax Expense / Penalties", AccountType.Expense, null),
            (AccountCodes.PurchaseRoundingAdjustment, "Purchase Rounding Adjustment", AccountType.Expense, null),
            (AccountCodes.DepreciationExpense, "Depreciation Expense", AccountType.Expense, null),
            (AccountCodes.InterestExpense, "Interest Expense", AccountType.Expense, null),
            (AccountCodes.ExchangeGainLoss, "Exchange Gain/Loss", AccountType.Expense, null),
        };
        var missingAccounts = accountDefaults
            .Where(a => !existingAccountCodes.Contains(a.Code, StringComparer.OrdinalIgnoreCase))
            .Select(a => new ChartOfAccount
            {
                Code = a.Code,
                Name = a.Name,
                AccountType = a.Type,
                NormalBalance = a.Normal ?? (a.Type is AccountType.Asset or AccountType.Expense ? NormalBalance.Debit : NormalBalance.Credit),
                IsPostable = true,
                TenantId = tenantId,
                IsSystemAccount = true,
                CreatedBy = "system"
            })
            .ToList();
        if (missingAccounts.Count > 0)
            context.ChartOfAccounts.AddRange(missingAccounts);

        if (missingAccounts.Count > 0)
            await context.SaveChangesAsync();

        var tenantAccounts = await context.ChartOfAccounts.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId)
            .Select(a => new { a.Code, a.Id })
            .ToListAsync();
        var accountByCode = tenantAccounts
            .GroupBy(a => a.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

        var existingMappings = await context.AccountMappings.IgnoreQueryFilters()
            .Include(m => m.ChartOfAccount)
            .Where(m => m.TenantId == tenantId)
            .ToListAsync();

        foreach (var definition in AccountMappingCatalogue.All)
        {
            var existing = existingMappings.FirstOrDefault(m =>
                m.TransactionType == definition.TransactionType &&
                string.Equals(m.MappingKey, definition.MappingKey, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                var legacyCode = AccountMappingCatalogue.LegacyDefaultAccountCode(definition);
                var currentCode = AccountMappingCatalogue.DefaultAccountCode(definition);
                if (!string.Equals(legacyCode, currentCode, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(existing.ChartOfAccount?.Code, legacyCode, StringComparison.OrdinalIgnoreCase)
                    && accountByCode.TryGetValue(currentCode, out var remappedAccountId))
                    existing.ChartOfAccountId = remappedAccountId;
                continue;
            }

            if (!accountByCode.TryGetValue(AccountMappingCatalogue.DefaultAccountCode(definition), out var accountId))
                continue;

            context.AccountMappings.Add(new AccountMapping
            {
                TransactionType = definition.TransactionType,
                MappingKey = definition.MappingKey,
                ChartOfAccountId = accountId,
                TenantId = tenantId,
                IsActive = true,
                CreatedBy = "system"
            });
        }
        await context.SaveChangesAsync();
    }
    /// <summary>
    /// Renames the legacy "Admin" role to <see cref="Roles.TenantAdmin"/>. Identity stores role
    /// assignments by role id, so renaming the role keeps every existing user assignment intact.
    /// If a "TenantAdmin" role already exists, users are moved across before the legacy role is
    /// removed.
    /// </summary>
    private static async Task MigrateLegacyAdminRoleAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager)
    {
        const string legacyRoleName = "Admin";

        var legacyRole = await roleManager.FindByNameAsync(legacyRoleName);
        if (legacyRole is null)
        {
            return;
        }

        var tenantAdminRole = await roleManager.FindByNameAsync(Roles.TenantAdmin);
        if (tenantAdminRole is null)
        {
            legacyRole.Name = Roles.TenantAdmin;
            legacyRole.NormalizedName = roleManager.NormalizeKey(Roles.TenantAdmin);
            await roleManager.UpdateAsync(legacyRole);
            return;
        }

        if (tenantAdminRole.Id == legacyRole.Id)
        {
            return;
        }

        var users = await userManager.GetUsersInRoleAsync(legacyRoleName);
        foreach (var user in users)
        {
            if (!await userManager.IsInRoleAsync(user, Roles.TenantAdmin))
            {
                await userManager.AddToRoleAsync(user, Roles.TenantAdmin);
            }

            await userManager.RemoveFromRoleAsync(user, legacyRoleName);
        }

        await roleManager.DeleteAsync(legacyRole);
    }

    private static async Task SeedUsersAsync(UserManager<ApplicationUser> userManager, Guid tenantId)
    {
        const string password = "User@123!";

        var users = new (string Name, string Role, string Department, string Phone, bool IsActive)[]
        {
            ("Sofia Anderson", Roles.Manager, "Operations", "+1-555-3101", true),
            ("Marcus Chen", Roles.Manager, "Sales", "+1-555-3102", true),
            ("Emily Rodriguez", Roles.Sales, "Sales", "+1-555-3103", true),
            ("David Okafor", Roles.Sales, "Sales", "+1-555-3104", true),
            ("Lena Petrova", Roles.Purchasing, "Procurement", "+1-555-3105", true),
            ("James Whitfield", Roles.Purchasing, "Procurement", "+1-555-3106", false),
            ("Aisha Khan", Roles.WarehouseStaff, "Warehouse", "+1-555-3107", true),
            ("Tomasz Nowak", Roles.WarehouseStaff, "Warehouse", "+1-555-3108", true),
            ("Grace Lin", Roles.Viewer, "Finance", "+1-555-3109", true),
            ("Daniel Mensah", Roles.Viewer, "Support", "+1-555-3110", true)
        };

        foreach (var u in users)
        {
            var localPart = u.Name.ToLower().Replace(" ", ".").Replace("'", "");
            var email = $"{localPart}@tradeflow.local";
            if (await userManager.FindByEmailAsync(email) != null)
                continue;

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = u.Name,
                Department = u.Department,
                PhoneNumber = u.Phone,
                TenantId = tenantId,
                EmailConfirmed = true,
                IsActive = u.IsActive,
                CreatedAt = DateTime.UtcNow.AddDays(-30),
                LastLoginAt = u.IsActive ? DateTime.UtcNow.AddDays(-1) : null
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded && u.IsActive)
                await userManager.AddToRoleAsync(user, u.Role);
        }
    }

    public static async Task InitializeLoadTestDataAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var tenantId = Guid.Parse(AppConstants.DefaultTenantId);
        context.DisableAuditLogging = true;
        try
        {
            var tenants = await EnsureLoadTestTenantsAsync(context);
            foreach (var tenant in tenants)
            {
                await EnsureLoadTestPrerequisitesAsync(context, tenant.Id);
                await SeedLoadTestDataAsync(context, tenant.Id);
            }
        }
        finally
        {
            context.DisableAuditLogging = false;
        }
    }

    private static async Task<List<Tenant>> EnsureLoadTestTenantsAsync(ApplicationDbContext context)
    {
        var tenants = await context.Tenants
            .OrderBy(tenant => tenant.CompanyCode)
            .ToListAsync();
        var newTenants = new List<Tenant>();

        for (var index = tenants.Count; index < TenantTarget; index++)
        {
            newTenants.Add(new Tenant
            {
                Id = index == 0 ? Guid.Parse(AppConstants.DefaultTenantId) : Guid.NewGuid(),
                CompanyCode = $"load-{index + 1:D2}",
                CompanyName = $"Load Test Tenant {index + 1:D2}",
                TenantStatus = TenantStatus.Active,
                CreatedBy = "load-test-seed"
            });
        }

        if (newTenants.Count > 0)
            await AddInBatchesAsync(context, newTenants);

        return await context.Tenants
            .OrderBy(tenant => tenant.CompanyCode)
            .Take(TenantTarget)
            .ToListAsync();
    }

    private static async Task EnsureLoadTestPrerequisitesAsync(ApplicationDbContext context, Guid tenantId)
    {
        const string createdBy = "load-test-seed";

        if (!await context.Warehouses.IgnoreQueryFilters().AnyAsync(warehouse => warehouse.TenantId == tenantId))
        {
            context.Warehouses.Add(new Warehouse
            {
                Name = "Load Test Warehouse",
                Code = $"LT-WH-{tenantId:N}"[..20],
                Location = "Load Test Location",
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }

        if (!await context.Customers.IgnoreQueryFilters().AnyAsync(customer => customer.TenantId == tenantId))
        {
            context.Customers.Add(new Customer
            {
                CustomerName = "Load Test Customer",
                ContactPersonName = "Load Test Contact",
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }

        if (!await context.Suppliers.IgnoreQueryFilters().AnyAsync(supplier => supplier.TenantId == tenantId))
        {
            context.Suppliers.Add(new Supplier
            {
                SupplierName = "Load Test Supplier",
                ContactPersonName = "Load Test Contact",
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedLoadTestDataAsync(ApplicationDbContext context, Guid tenantId)
    {
        const string createdBy = "load-test-seed";
        var random = new Random(20260903);

        var categories = await context.Categories.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId).OrderBy(c => c.Name).ToListAsync();
        var newCategories = new List<Category>();
        for (var index = categories.Count; index < CategoryTarget; index++)
        {
            newCategories.Add(new Category
            {
                Name = $"Load Category {index + 1:D4}",
                Description = "Synthetic load-test category",
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }
        await AddInBatchesAsync(context, newCategories);
        categories.AddRange(newCategories);
        categories = await context.Categories.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId).OrderBy(c => c.Name).Take(CategoryTarget).ToListAsync();

        var brands = await context.Brands.IgnoreQueryFilters()
            .Where(b => b.TenantId == tenantId).OrderBy(b => b.BrandCode).ToListAsync();
        var newBrands = new List<Brand>();
        for (var index = brands.Count; index < BrandTarget; index++)
        {
            newBrands.Add(new Brand
            {
                Name = $"Load Brand {index + 1:D4}",
                BrandCode = $"LB-{index + 1:D5}",
                Description = "Synthetic load-test brand",
                Status = "Active",
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }
        await AddInBatchesAsync(context, newBrands);
        brands.AddRange(newBrands);

        var products = await context.Products.IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId).OrderBy(p => p.SKU).ToListAsync();
        var newProducts = new List<Product>();
        for (var index = products.Count; index < ProductTarget; index++)
        {
            var cost = Math.Round((decimal)(random.NextDouble() * 490 + 10), 2);
            newProducts.Add(new Product
            {
                Name = $"Load Product {index + 1:D5}",
                SKU = $"LOAD-{index + 1:D6}",
                Barcode = $"990{index + 1:D10}",
                Description = "Synthetic load-test product",
                CostPrice = cost,
                SellingPrice = Math.Round(cost * 1.35m, 2),
                WholeSellingPrice = Math.Round(cost * 1.2m, 2),
                ReorderStockLevel = random.Next(5, 50),
                MinOrderQuantity = random.Next(1, 10),
                CategoryId = categories[index % categories.Count].Id,
                BrandId = brands[index % brands.Count].Id,
                Unit = "Each",
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }
        await AddInBatchesAsync(context, newProducts);
        products.AddRange(newProducts);

        var warehouses = await context.Warehouses.IgnoreQueryFilters()
            .Where(w => w.TenantId == tenantId).OrderBy(w => w.Code).ToListAsync();
        var customers = await context.Customers.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId).OrderBy(c => c.CustomerName).ToListAsync();
        var suppliers = await context.Suppliers.IgnoreQueryFilters()
            .Where(s => s.TenantId == tenantId).OrderBy(s => s.SupplierName).ToListAsync();
        if (warehouses.Count == 0 || customers.Count == 0 || suppliers.Count == 0 || products.Count == 0)
            throw new InvalidOperationException("Load-test data requires a seeded warehouse, customer, supplier, and product.");

        var salesOrders = await context.SalesOrders.IgnoreQueryFilters()
            .Where(o => o.TenantId == tenantId).CountAsync();
        var newSalesOrders = new List<SalesOrder>();
        for (var index = salesOrders; index < SalesOrderTarget; index++)
        {
            var subtotal = Math.Round((decimal)(random.NextDouble() * 4900 + 100), 2);
            newSalesOrders.Add(new SalesOrder
            {
                OrderNumber = $"LOAD-SO-{index + 1:D6}",
                CustomerId = customers[index % customers.Count].Id,
                WarehouseId = warehouses[index % warehouses.Count].Id,
                OrderDate = DateTime.UtcNow.AddDays(-random.Next(0, 730)),
                Status = (OrderStatus)(index % 5),
                SubTotal = subtotal,
                TaxAmount = Math.Round(subtotal * 0.1m, 2),
                TotalAmount = Math.Round(subtotal * 1.1m, 2),
                PaidAmount = 0,
                DueAmount = Math.Round(subtotal * 1.1m, 2),
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }
        await AddInBatchesAsync(context, newSalesOrders);

        var purchaseOrders = await context.PurchaseOrders.IgnoreQueryFilters()
            .Where(o => o.TenantId == tenantId).CountAsync();
        var newPurchaseOrders = new List<PurchaseOrder>();
        for (var index = purchaseOrders; index < PurchaseOrderTarget; index++)
        {
            var subtotal = Math.Round((decimal)(random.NextDouble() * 9800 + 200), 2);
            newPurchaseOrders.Add(new PurchaseOrder
            {
                OrderNumber = $"LOAD-PO-{index + 1:D6}",
                SupplierId = suppliers[index % suppliers.Count].Id,
                WarehouseId = warehouses[index % warehouses.Count].Id,
                PurchaseDate = DateTime.UtcNow.AddDays(-random.Next(0, 730)),
                Status = (PurchaseOrderStatus)(index % 5),
                SubTotal = subtotal,
                TaxAmount = Math.Round(subtotal * 0.1m, 2),
                TotalAmount = Math.Round(subtotal * 1.1m, 2),
                PaidAmount = 0,
                DueAmount = Math.Round(subtotal * 1.1m, 2),
                TenantId = tenantId,
                CreatedBy = createdBy
            });
        }
        await AddInBatchesAsync(context, newPurchaseOrders);
    }

    private static async Task AddInBatchesAsync<TEntity>(ApplicationDbContext context, IEnumerable<TEntity> entities, int batchSize = 500)
        where TEntity : class
    {
        var batch = new List<TEntity>(batchSize);
        foreach (var entity in entities)
        {
            batch.Add(entity);
            if (batch.Count < batchSize)
                continue;

            context.AddRange(batch);
            await context.SaveChangesAsync();
            batch.Clear();
        }

        if (batch.Count > 0)
        {
            context.AddRange(batch);
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedDummyDataAsync(ApplicationDbContext context, Guid tenantId)
    {
        var cb = "system";
        var rng = new Random(42); // fixed seed for reproducibility

        // --- Currencies (add more beyond default USD) ---
        var usd = await context.Currencies.IgnoreQueryFilters().FirstAsync(c => c.TenantId == tenantId && c.Code == "USD");
        var extraCurrencies = new List<Currency>();
        string[][] currData = [["EUR", "Euro", "€"], ["GBP", "British Pound", "£"], ["JPY", "Japanese Yen", "¥"], ["CAD", "Canadian Dollar", "C$"], ["AUD", "Australian Dollar", "A$"], ["CHF", "Swiss Franc", "Fr"], ["INR", "Indian Rupee", "₹"], ["CNY", "Chinese Yuan", "¥"], ["BRL", "Brazilian Real", "R$"], ["KRW", "South Korean Won", "₩"], ["SGD", "Singapore Dollar", "S$"], ["MXN", "Mexican Peso", "$"], ["NZD", "New Zealand Dollar", "NZ$"], ["SEK", "Swedish Krona", "kr"], ["NOK", "Norwegian Krone", "kr"], ["DKK", "Danish Krone", "kr"], ["HKD", "Hong Kong Dollar", "HK$"], ["ZAR", "South African Rand", "R"], ["AED", "UAE Dirham", "د.إ"]];
        if (!await context.Currencies.IgnoreQueryFilters().AnyAsync(c => c.TenantId == tenantId && c.Code == "EUR"))
        {
            foreach (var cd in currData)
                extraCurrencies.Add(new Currency { Code = cd[0], Name = cd[1], Symbol = cd[2], DecimalPlaces = cd[0] == "JPY" || cd[0] == "KRW" ? 0 : 2, TenantId = tenantId, CreatedBy = cb });
            context.Currencies.AddRange(extraCurrencies);
            await context.SaveChangesAsync();
        }

        // --- Categories (20 total incl existing) ---
        var categories = await context.Categories.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId).OrderBy(c => c.Name).ToListAsync();
        if (categories.Count < 20)
        {
            var catNames = new[] { "Electronics", "Furniture", "Office Supplies", "Raw Materials", "Packaging", "Tools & Hardware", "Safety Equipment", "Cleaning Supplies", "Automotive Parts", "Medical Supplies", "Food & Beverages", "Textiles", "Chemicals", "Machinery", "Plumbing", "Electrical", "Building Materials", "Garden & Outdoor", "Sports Equipment" };
            var existingNames = categories.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var newCategories = new List<Category>();
            foreach (var cn in catNames)
            {
                if (existingNames.Contains(cn))
                    continue;

                newCategories.Add(new Category { Name = cn, Description = $"{cn} products", TenantId = tenantId, CreatedBy = cb });
            }

            if (newCategories.Count > 0)
            {
                context.Categories.AddRange(newCategories);
                await context.SaveChangesAsync();
                categories.AddRange(newCategories);
            }
        }

        // --- Brands (10 test records) ---
        if (!await context.Brands.IgnoreQueryFilters().AnyAsync(b => b.TenantId == tenantId))
        {
            var brands = new[]
            {
                new Brand { Name = "Apex Industrial", BrandCode = "BR-001", Description = "General industrial supplies brand", LogoUrl = "https://example.com/logos/apex-industrial.png", Status = "Active", OriginCompany = "Apex Holdings", OriginCountry = "USA", FoundedYear = 2008, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "NorthStar Tools", BrandCode = "BR-002", Description = "Professional tools and equipment", LogoUrl = "https://example.com/logos/northstar-tools.png", Status = "Active", OriginCompany = "NorthStar Group", OriginCountry = "Canada", FoundedYear = 2011, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "Vertex Office", BrandCode = "BR-003", Description = "Office furniture and accessories", LogoUrl = "https://example.com/logos/vertex-office.png", Status = "Active", OriginCompany = "Vertex Brands", OriginCountry = "Germany", FoundedYear = 2014, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "PrimeTech Solutions", BrandCode = "BR-004", Description = "Electronics and IT peripherals", LogoUrl = "https://example.com/logos/primetech-solutions.png", Status = "Active", OriginCompany = "PrimeTech Group", OriginCountry = "Japan", FoundedYear = 2005, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "GreenField Packaging", BrandCode = "BR-005", Description = "Packaging and shipping materials", LogoUrl = "https://example.com/logos/greenfield-packaging.png", Status = "Active", OriginCompany = "GreenField Industries", OriginCountry = "UK", FoundedYear = 2018, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "Metro Supply Co", BrandCode = "BR-006", Description = "Everyday supply chain essentials", LogoUrl = "https://example.com/logos/metro-supply.png", Status = "Active", OriginCompany = "Metro Supply Group", OriginCountry = "USA", FoundedYear = 2010, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "Summit Safety", BrandCode = "BR-007", Description = "Safety and protective equipment", LogoUrl = "https://example.com/logos/summit-safety.png", Status = "Active", OriginCompany = "Summit Safety Ltd", OriginCountry = "Australia", FoundedYear = 2013, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "Orbit Maintenance", BrandCode = "BR-008", Description = "Maintenance and facility products", LogoUrl = "https://example.com/logos/orbit-maintenance.png", Status = "Inactive", OriginCompany = "Orbit Works", OriginCountry = "Singapore", FoundedYear = 2016, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "Fusion Components", BrandCode = "BR-009", Description = "Parts and component supplies", LogoUrl = "https://example.com/logos/fusion-components.png", Status = "Active", OriginCompany = "Fusion Manufacturing", OriginCountry = "South Korea", FoundedYear = 2002, TenantId = tenantId, CreatedBy = cb },
                new Brand { Name = "Crestline Trade", BrandCode = "BR-010", Description = "Wholesale trading brand", LogoUrl = "https://example.com/logos/crestline-trade.png", Status = "Active", OriginCompany = "Crestline International", OriginCountry = "India", FoundedYear = 2019, TenantId = tenantId, CreatedBy = cb }
            };
            context.Brands.AddRange(brands);
            await context.SaveChangesAsync();
        }

        // --- Warehouses (20 total incl existing) ---
        var warehouses = await context.Warehouses.IgnoreQueryFilters()
            .Where(w => w.TenantId == tenantId).OrderBy(w => w.Code).ToListAsync();
        if (warehouses.Count < 20)
        {
            var existingCodes = warehouses.Select(w => w.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var whNames = new[] { "North Warehouse", "South Warehouse", "East Warehouse", "West Warehouse", "Downtown Depot", "Airport Storage", "Port Facility", "Cold Storage A", "Cold Storage B", "Overflow Storage", "Returns Center", "Distribution Hub", "Regional DC-1", "Regional DC-2", "Regional DC-3", "Express Bay", "Bulk Storage", "Hazmat Store", "Tech Vault" };
            var newWarehouses = new List<Warehouse>();
            for (int i = 0; i < whNames.Length; i++)
            {
                var code = $"WH-{i + 2:D3}";
                if (existingCodes.Contains(code))
                    continue;

                newWarehouses.Add(new Warehouse { Name = whNames[i], Code = code, Location = $"Location {i + 2}", Address = $"{100 + i * 10} Industrial Ave, City {i + 1}", TenantId = tenantId, CreatedBy = cb });
            }

            if (newWarehouses.Count > 0)
            {
                context.Warehouses.AddRange(newWarehouses);
                await context.SaveChangesAsync();
                warehouses.AddRange(newWarehouses);
            }
        }

        // --- Products (20) ---
        var products = new List<Product>();
        if (await context.Products.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId) < 20)
        {
            string[][] prodData = [
                ["Wireless Mouse","SKU-0001","8901234560001"],["Mechanical Keyboard","SKU-0002","8901234560002"],["USB-C Hub","SKU-0003","8901234560003"],
                ["27\" Monitor","SKU-0004","8901234560004"],["Desk Lamp","SKU-0005","8901234560005"],["Ergonomic Chair","SKU-0006","8901234560006"],
                ["Standing Desk","SKU-0007","8901234560007"],["Webcam HD","SKU-0008","8901234560008"],["Noise-Cancelling Headphones","SKU-0009","8901234560009"],
                ["Laptop Stand","SKU-0010","8901234560010"],["Printer Paper A4","SKU-0011","8901234560011"],["Whiteboard Marker Set","SKU-0012","8901234560012"],
                ["Cable Management Kit","SKU-0013","8901234560013"],["External SSD 1TB","SKU-0014","8901234560014"],["Wireless Charger","SKU-0015","8901234560015"],
                ["Power Strip 6-Outlet","SKU-0016","8901234560016"],["Desk Organizer","SKU-0017","8901234560017"],["Anti-Fatigue Mat","SKU-0018","8901234560018"],
                ["Document Scanner","SKU-0019","8901234560019"],["Label Printer","SKU-0020","8901234560020"]
            ];
            decimal[] costs = [12.50m, 35.00m, 18.00m, 180.00m, 15.00m, 220.00m, 350.00m, 25.00m, 95.00m, 20.00m, 3.50m, 5.00m, 8.00m, 55.00m, 12.00m, 10.00m, 7.50m, 22.00m, 120.00m, 65.00m];
            decimal[] sells = [24.99m, 69.99m, 34.99m, 349.99m, 29.99m, 449.99m, 699.99m, 49.99m, 199.99m, 39.99m, 7.99m, 12.99m, 16.99m, 109.99m, 24.99m, 19.99m, 14.99m, 44.99m, 249.99m, 129.99m];
            for (int i = 0; i < 20; i++)
            {
                products.Add(new Product
                {
                    Name = prodData[i][0],
                    SKU = prodData[i][1],
                    Barcode = prodData[i][2],
                    Description = $"High quality {prodData[i][0].ToLower()}",
                    CostPrice = costs[i],
                    SellingPrice = sells[i],
                    ReorderStockLevel = rng.Next(5, 25),
                    MinOrderQuantity = rng.Next(1, 10),
                    CategoryId = categories[i % categories.Count].Id,
                    //Weight = Math.Round((decimal)(rng.NextDouble() * 10 + 0.1), 2),
                    //Volume = Math.Round((decimal)(rng.NextDouble() * 5 + 0.1), 2),
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            context.Products.AddRange(products);
            await context.SaveChangesAsync();
        }
        else
        {
            products = await context.Products.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).OrderBy(p => p.SKU).Take(20).ToListAsync();
        }

        // --- Customers (20) ---
        var customers = new List<Customer>();
        if (await context.Customers.IgnoreQueryFilters().CountAsync(c => c.TenantId == tenantId) < 20)
        {
            string[] custNames = ["Acme Corp", "Global Industries", "TechStart LLC", "Prime Solutions", "Nexus Trading", "Blue Sky Imports", "Green Valley Co", "Summit Enterprises", "Pacific Rim Ltd", "Atlas Distributors", "Metro Supplies Inc", "Horizon Group", "Phoenix Materials", "Silverline Corp", "Diamond Services", "Quantum Retail", "Edge Computing Co", "Pinnacle Foods", "Coastal Shipping", "Harbor Logistics"];
            for (int i = 0; i < 20; i++)
            {
                customers.Add(new Customer
                {
                    CustomerName = custNames[i],
                    CustomerEmail = $"contact@{custNames[i].ToLower().Replace(" ", "").Replace(".", "").Replace("'", "")}.com",
                    CustomerPhone = $"+1-555-{1000 + i:D4}",
                    Address = $"{100 + i * 5} Commerce St",
                    City = new[] { "New York", "Los Angeles", "Chicago", "Houston", "Phoenix", "Philadelphia", "San Antonio", "San Diego", "Dallas", "Austin", "Jacksonville", "Fort Worth", "Columbus", "Charlotte", "Indianapolis", "San Francisco", "Seattle", "Denver", "Nashville", "Portland" }[i],
                    State = new[] { "NY", "CA", "IL", "TX", "AZ", "PA", "TX", "CA", "TX", "TX", "FL", "TX", "OH", "NC", "IN", "CA", "WA", "CO", "TN", "OR" }[i],
                    Country = "US",
                    PostalCode = $"{10001 + i * 100}",
                    CreditLimit = (i + 1) * 5000m,
                    PaymentTerms = new[] { "Net 30", "Net 15", "Net 60", "Net 45", "COD" }[i % 5],
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            context.Customers.AddRange(customers);
            await context.SaveChangesAsync();
        }
        else
        {
            customers = await context.Customers.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).OrderBy(c => c.CustomerName).Take(20).ToListAsync();
        }

        // --- Suppliers (20) ---
        var suppliers = new List<Supplier>();
        if (await context.Suppliers.IgnoreQueryFilters().CountAsync(s => s.TenantId == tenantId) < 20)
        {
            string[] suppNames = ["TechParts Intl", "OfficePlus Co", "FurniPro Mfg", "RawMat Supply", "PackRight Inc", "ToolMaster Ltd", "SafeGuard Corp", "CleanPro Supplies", "AutoParts Direct", "MedEquip Wholesale", "Gourmet Dist", "TextileCraft", "ChemSource Ltd", "HeavyDuty Mfg", "PlumbWorks Co", "ElectroParts Inc", "BuildRight Supply", "GreenGarden Co", "SportsGear Mfg", "TechVault Supply"];
            for (int i = 0; i < 20; i++)
            {
                suppliers.Add(new Supplier
                {
                    SupplierName = suppNames[i],
                    SupplierEmail = $"sales@{suppNames[i].ToLower().Replace(" ", "").Replace(".", "").Replace("'", "")}.com",
                    SupplierPhone = $"+1-555-{2000 + i:D4}",
                    Address = $"{200 + i * 10} Supplier Blvd",
                    City = "Industry City",
                    State = "CA",
                    Country = "US",
                    PostalCode = $"{90001 + i * 10}",
                    PaymentTerms = new[] { "Net 30", "Net 45", "Net 60", "Net 15", "COD" }[i % 5],
                    LeadTimeDays = rng.Next(3, 21),
                    Rating = Math.Round(3.0m + (decimal)(rng.NextDouble() * 2), 1),
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            context.Suppliers.AddRange(suppliers);
            await context.SaveChangesAsync();
        }
        else
        {
            suppliers = await context.Suppliers.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).OrderBy(s => s.SupplierName).Take(20).ToListAsync();
        }

        // --- Inventory (20 records - one per product in main warehouse) ---
        if (await context.Inventories.IgnoreQueryFilters().CountAsync(inv => inv.TenantId == tenantId) < 20)
        {
            var mainWh = warehouses.First();
            for (int i = 0; i < 20; i++)
            {
                context.Inventories.Add(new Inventory
                {
                    ProductId = products[i].Id,
                    WarehouseId = mainWh.Id,
                    Quantity = rng.Next(10, 500),
                    ReservedQuantity = rng.Next(0, 10),
                    LastStockDate = DateTime.UtcNow.AddDays(-rng.Next(1, 60)),
                    BinLocation = $"A{i / 5 + 1}-R{i % 5 + 1}-S{rng.Next(1, 10)}",
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Stock Movements (20) ---
        if (await context.StockMovements.IgnoreQueryFilters().CountAsync(m => m.TenantId == tenantId) < 20)
        {
            var types = new[] { StockMovementType.In, StockMovementType.Out, StockMovementType.Adjustment, StockMovementType.Transfer, StockMovementType.In };
            for (int i = 0; i < 20; i++)
            {
                context.StockMovements.Add(new StockMovement
                {
                    ProductId = products[i % 20].Id,
                    ToWarehouseId = warehouses[i % warehouses.Count].Id,
                    Type = types[i % types.Length],
                    Quantity = rng.Next(1, 100),
                    Reference = $"SM-{2026}{i + 1:D4}",
                    Notes = $"Stock movement #{i + 1}",
                    MovementDate = DateTime.UtcNow.AddDays(-rng.Next(1, 90)),
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Sales Orders (20 with items) ---
        var salesOrders = new List<SalesOrder>();
        if (await context.SalesOrders.IgnoreQueryFilters().CountAsync(o => o.TenantId == tenantId) < 20)
        {
            var statuses = new[] { OrderStatus.Pending, OrderStatus.Approved, OrderStatus.Shipped, OrderStatus.Delivered, OrderStatus.Packed };
            for (int i = 0; i < 20; i++)
            {
                var items = new List<SalesOrderItem>();
                var itemCount = rng.Next(1, 4);
                decimal subTotal = 0;
                for (int j = 0; j < itemCount; j++)
                {
                    var prod = products[(i + j) % 20];
                    var qty = rng.Next(1, 10);
                    var lineTotal = prod.SellingPrice * qty;
                    subTotal += lineTotal;
                    items.Add(new SalesOrderItem
                    {
                        ProductId = prod.Id,
                        Quantity = qty,
                        UnitPrice = prod.SellingPrice,
                        LineTotalPrice = lineTotal,
                        TenantId = tenantId,
                        CreatedBy = cb
                    });
                }
                var taxAmt = subTotal * 0.10m;
                var so = new SalesOrder
                {
                    OrderNumber = $"SO-{2026}{i + 1:D4}",
                    CustomerId = customers[i % 20].Id,
                    WarehouseId = warehouses[0].Id,
                    OrderDate = DateTime.UtcNow.AddDays(-rng.Next(1, 120)),
                    Status = statuses[i % statuses.Length],
                    SubTotal = subTotal,
                    TaxAmount = taxAmt,
                    TotalAmount = subTotal + taxAmt,
                    ShippingAddress = customers[i % 20].Address,
                    ExpectedDeliveryDate = DateTime.UtcNow.AddDays(rng.Next(5, 30)),
                    Items = items,
                    TenantId = tenantId,
                    CreatedBy = cb
                };
                salesOrders.Add(so);
            }
            context.SalesOrders.AddRange(salesOrders);
            await context.SaveChangesAsync();
        }
        else
        {
            salesOrders = await context.SalesOrders.IgnoreQueryFilters().Where(o => o.TenantId == tenantId).OrderBy(o => o.OrderNumber).Take(20).ToListAsync();
        }

        // --- Purchase Orders (20 with items) ---
        var purchaseOrders = new List<PurchaseOrder>();
        if (await context.PurchaseOrders.IgnoreQueryFilters().CountAsync(o => o.TenantId == tenantId) < 20)
        {
            var statuses = new[] { PurchaseOrderStatus.Draft, PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Approved, PurchaseOrderStatus.Received, PurchaseOrderStatus.PartiallyReceived };
            for (int i = 0; i < 20; i++)
            {
                var items = new List<PurchaseOrderItem>();
                var itemCount = rng.Next(1, 4);
                decimal subTotal = 0;
                for (int j = 0; j < itemCount; j++)
                {
                    var prod = products[(i + j) % 20];
                    var qty = rng.Next(5, 50);
                    var lineTotal = prod.CostPrice * qty;
                    subTotal += lineTotal;
                    items.Add(new PurchaseOrderItem
                    {
                        ProductId = prod.Id,
                        Quantity = qty,
                        UnitPrice = prod.CostPrice,
                        ReceivedQuantity = statuses[i % statuses.Length] == PurchaseOrderStatus.Received ? qty : 0,
                        TaxRate = 10m,
                        TaxAmount = lineTotal * 0.10m,
                        LineTotal = lineTotal,
                        TenantId = tenantId,
                        CreatedBy = cb
                    });
                }
                var taxAmt = subTotal * 0.10m;
                var po = new PurchaseOrder
                {
                    OrderNumber = $"PO-{2026}{i + 1:D4}",
                    SupplierId = suppliers[i % 20].Id,
                    WarehouseId = warehouses[0].Id,
                    PurchaseDate = DateTime.UtcNow.AddDays(-rng.Next(1, 120)),
                    Status = statuses[i % statuses.Length],
                    SubTotal = subTotal,
                    TaxAmount = taxAmt,
                    TotalAmount = subTotal + taxAmt,
                    ExpectedDeliveryDate = DateTime.UtcNow.AddDays(rng.Next(7, 45)),
                    Items = items,
                    TenantId = tenantId,
                    CreatedBy = cb
                };
                purchaseOrders.Add(po);
            }
            context.PurchaseOrders.AddRange(purchaseOrders);
            await context.SaveChangesAsync();
        }
        else
        {
            purchaseOrders = await context.PurchaseOrders.IgnoreQueryFilters().Where(o => o.TenantId == tenantId).OrderBy(o => o.OrderNumber).Take(20).ToListAsync();
        }

        // --- Sales Quotes (20 with items) ---
        if (await context.SalesQuotes.IgnoreQueryFilters().CountAsync(q => q.TenantId == tenantId) < 20)
        {
            var statuses = new[] { QuoteStatus.Draft, QuoteStatus.Sent, QuoteStatus.Accepted, QuoteStatus.Rejected, QuoteStatus.Expired };
            for (int i = 0; i < 20; i++)
            {
                var items = new List<SalesQuoteItem>();
                var prod = products[i % 20];
                var qty = rng.Next(1, 15);
                var lineTotal = prod.SellingPrice * qty;
                items.Add(new SalesQuoteItem
                {
                    ProductId = prod.Id,
                    Quantity = qty,
                    UnitPrice = prod.SellingPrice,
                    TaxRate = 10m,
                    TaxAmount = lineTotal * 0.10m,
                    LineTotal = lineTotal,
                    TenantId = tenantId,
                    CreatedBy = cb
                });
                context.SalesQuotes.Add(new SalesQuote
                {
                    QuoteNumber = $"QT-{2026}{i + 1:D4}",
                    CustomerId = customers[i % 20].Id,
                    Status = statuses[i % statuses.Length],
                    QuoteDate = DateTime.UtcNow.AddDays(-rng.Next(1, 60)),
                    ValidUntil = DateTime.UtcNow.AddDays(rng.Next(15, 60)),
                    SubTotal = lineTotal,
                    TaxAmount = lineTotal * 0.10m,
                    TotalAmount = lineTotal * 1.10m,
                    Items = items,
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Invoices (20) ---
        var invoices = new List<Invoice>();
        if (await context.Invoices.IgnoreQueryFilters().CountAsync(inv => inv.TenantId == tenantId) < 20)
        {
            var invStatuses = new[] { InvoiceStatus.Draft, InvoiceStatus.Sent, InvoiceStatus.Paid, InvoiceStatus.PartiallyPaid, InvoiceStatus.Overdue };
            for (int i = 0; i < 20; i++)
            {
                var isSales = i < 10;
                var subTotal = (i + 1) * 250m;
                var taxAmt = subTotal * 0.10m;
                var totalAmt = subTotal + taxAmt;
                var inv = new Invoice
                {
                    InvoiceNumber = $"INV-{2026}{i + 1:D4}",
                    InvoiceType = isSales ? InvoiceType.Sales : InvoiceType.Purchase,
                    Status = invStatuses[i % invStatuses.Length],
                    SalesOrderId = isSales ? salesOrders[i].Id : null,
                    PurchaseOrderId = !isSales ? purchaseOrders[i - 10].Id : null,
                    CustomerId = isSales ? customers[i].Id : null,
                    SupplierId = !isSales ? suppliers[i - 10].Id : null,
                    InvoiceDate = DateTime.UtcNow.AddDays(-rng.Next(1, 90)),
                    DueDate = DateTime.UtcNow.AddDays(rng.Next(-15, 45)),
                    SubTotal = subTotal,
                    TaxAmount = taxAmt,
                    TotalAmount = totalAmt,
                    PaidAmount = invStatuses[i % invStatuses.Length] == InvoiceStatus.Paid ? totalAmt : invStatuses[i % invStatuses.Length] == InvoiceStatus.PartiallyPaid ? totalAmt * 0.5m : 0m,
                    TenantId = tenantId,
                    CreatedBy = cb
                };
                invoices.Add(inv);
            }
            context.Invoices.AddRange(invoices);
            await context.SaveChangesAsync();
        }
        else
        {
            invoices = await context.Invoices.IgnoreQueryFilters().Where(inv => inv.TenantId == tenantId).OrderBy(inv => inv.InvoiceNumber).Take(20).ToListAsync();
        }

        // --- Payments (20) ---
        if (await context.Payments.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId) < 20)
        {
            var methods = new[] { PaymentMethod.BankTransfer, PaymentMethod.Cash, PaymentMethod.Check, PaymentMethod.CreditCard, PaymentMethod.Other };
            for (int i = 0; i < 20; i++)
            {
                var isReceipt = i < 10;
                context.Payments.Add(new Payment
                {
                    PaymentNumber = $"PAY-{2026}{i + 1:D4}",
                    PaymentType = isReceipt ? PaymentType.Receipt : PaymentType.Payment,
                    InvoiceId = invoices[i].Id,
                    CustomerId = isReceipt ? customers[i].Id : null,
                    SupplierId = !isReceipt ? suppliers[i - 10].Id : null,
                    Amount = (i + 1) * 150m,
                    PaymentDate = DateTime.UtcNow.AddDays(-rng.Next(1, 60)),
                    PaymentMethod = methods[i % methods.Length],
                    Reference = $"REF-{rng.Next(10000, 99999)}",
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Journal Entries (20 with lines) ---
        if (await context.JournalEntries.IgnoreQueryFilters().CountAsync(j => j.TenantId == tenantId) < 20)
        {
            var accounts = await context.ChartOfAccounts.IgnoreQueryFilters().Where(a => a.TenantId == tenantId).ToListAsync();
            var cashAcct = accounts.First(a => a.Code == AccountCodes.Cash);
            var arAcct = accounts.First(a => a.Code == AccountCodes.AccountsReceivable);
            var revenueAcct = accounts.First(a => a.Code == AccountCodes.SalesRevenue);
            var cogsAcct = accounts.First(a => a.Code == AccountCodes.CostOfGoodsSold);
            var invAcct = accounts.First(a => a.Code == AccountCodes.Inventory);
            var apAcct = accounts.First(a => a.Code == AccountCodes.AccountsPayable);

            for (int i = 0; i < 20; i++)
            {
                var amount = (i + 1) * 500m;
                Guid debitAcctId, creditAcctId;
                string desc;
                if (i % 4 == 0) { debitAcctId = arAcct.Id; creditAcctId = revenueAcct.Id; desc = $"Sales revenue entry #{i + 1}"; }
                else if (i % 4 == 1) { debitAcctId = cashAcct.Id; creditAcctId = arAcct.Id; desc = $"Cash receipt #{i + 1}"; }
                else if (i % 4 == 2) { debitAcctId = cogsAcct.Id; creditAcctId = invAcct.Id; desc = $"COGS entry #{i + 1}"; }
                else { debitAcctId = apAcct.Id; creditAcctId = cashAcct.Id; desc = $"Supplier payment #{i + 1}"; }

                context.JournalEntries.Add(new JournalEntry
                {
                    JournalNo = NumberGenerator.GenerateJournalNo(),
                    EntryDate = DateTime.UtcNow.AddDays(-rng.Next(1, 120)),
                    Description = desc,
                    Status = JournalStatus.Posted,
                    IsAutoPosted = false,
                    Lines = new List<JournalEntryLine>
                    {
                        new() { ChartOfAccountId = debitAcctId, Debit = amount, Credit = 0, Description = desc, TenantId = tenantId, CreatedBy = cb },
                        new() { ChartOfAccountId = creditAcctId, Debit = 0, Credit = amount, Description = desc, TenantId = tenantId, CreatedBy = cb }
                    },
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Price Lists (20) ---
        if (await context.PriceLists.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId) < 20)
        {
            for (int i = 0; i < 20; i++)
            {
                var pl = new PriceList
                {
                    Name = $"Price List {i + 1}",
                    IsDefault = i == 0,
                    EffectiveFrom = DateTime.UtcNow.AddDays(-90),
                    EffectiveTo = DateTime.UtcNow.AddDays(270),
                    TenantId = tenantId,
                    CreatedBy = cb
                };
                context.PriceLists.Add(pl);
            }
            await context.SaveChangesAsync();
        }

        // --- Delivery Notes (20) ---
        if (await context.DeliveryNotes.IgnoreQueryFilters().CountAsync(d => d.TenantId == tenantId) < 20)
        {
            for (int i = 0; i < 20; i++)
            {
                context.DeliveryNotes.Add(new DeliveryNote
                {
                    DeliveryNoteNumber = $"DN-{2026}{i + 1:D4}",
                    SalesOrderId = salesOrders[i % salesOrders.Count].Id,
                    Date = DateTime.UtcNow.AddDays(-rng.Next(1, 60)),
                    ShippedBy = new[] { "FedEx", "UPS", "DHL", "USPS", "Local Courier" }[i % 5],
                    TrackingNumber = $"TRK{rng.Next(100000000, 999999999)}",
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Shipments (20) ---
        if (await context.Shipments.IgnoreQueryFilters().CountAsync(s => s.TenantId == tenantId) < 20)
        {
            var shipStatuses = new[] { ShipmentStatus.Pending, ShipmentStatus.InTransit, ShipmentStatus.Delivered, ShipmentStatus.Delivered, ShipmentStatus.InTransit };
            for (int i = 0; i < 20; i++)
            {
                context.Shipments.Add(new Shipment
                {
                    SalesOrderId = salesOrders[i % salesOrders.Count].Id,
                    CarrierName = new[] { "FedEx", "UPS", "DHL", "USPS", "Maersk" }[i % 5],
                    TrackingNumber = $"SHP{rng.Next(100000000, 999999999)}",
                    ShipDate = DateTime.UtcNow.AddDays(-rng.Next(1, 30)),
                    EstimatedDelivery = DateTime.UtcNow.AddDays(rng.Next(1, 15)),
                    Status = shipStatuses[i % shipStatuses.Length],
                    FreightCost = Math.Round(15m + (decimal)(rng.NextDouble() * 200), 2),
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }

        // --- Tax Jurisdictions & Rates (bring to 20 each) ---
        var jurisdictions = await context.TaxJurisdictions.IgnoreQueryFilters().Where(t => t.TenantId == tenantId).ToListAsync();
        if (jurisdictions.Count < 20)
        {
            string[][] jurisdData = [["Federal", "FED", "US", ""], ["New York State", "NYS", "US", "NY"], ["California", "CAS", "US", "CA"], ["Texas", "TXS", "US", "TX"], ["Florida", "FLS", "US", "FL"], ["Illinois", "ILS", "US", "IL"], ["Pennsylvania", "PAS", "US", "PA"], ["Ohio", "OHS", "US", "OH"], ["Georgia", "GAS", "US", "GA"], ["Michigan", "MIS", "US", "MI"], ["Canada Federal", "CAN", "CA", ""], ["UK VAT", "GBV", "GB", ""], ["EU Standard", "EUS", "EU", ""], ["Japan CT", "JPT", "JP", ""], ["Australia GST", "AUG", "AU", ""], ["India GST", "ING", "IN", ""], ["Singapore GST", "SGG", "SG", ""], ["Brazil ISS", "BRI", "BR", ""], ["Mexico IVA", "MXI", "MX", ""]];
            for (int i = 0; i < jurisdData.Length; i++)
            {
                var tj = new TaxJurisdiction
                {
                    Name = jurisdData[i][0],
                    Code = jurisdData[i][1],
                    Country = jurisdData[i][2],
                    State = string.IsNullOrEmpty(jurisdData[i][3]) ? null : jurisdData[i][3],
                    TenantId = tenantId,
                    CreatedBy = cb
                };
                jurisdictions.Add(tj);
                context.TaxJurisdictions.Add(tj);
            }
            await context.SaveChangesAsync();

            // Add tax rates for each new jurisdiction
            var taxTypes = new[] { TaxType.VAT, TaxType.GST, TaxType.SalesTax, TaxType.ServiceTax };
            decimal[] rates = [7m, 8.875m, 7.25m, 6.25m, 6m, 6.25m, 6m, 4m, 5.75m, 6m, 5m, 20m, 21m, 10m, 10m, 18m, 9m, 5m, 16m];
            for (int i = 0; i < jurisdData.Length; i++)
            {
                context.TaxRates.Add(new TaxRate
                {
                    Name = $"{jurisdData[i][0]} Tax",
                    Rate = rates[i],
                    TaxType = taxTypes[i % taxTypes.Length],
                    TaxJurisdictionId = jurisdictions[i + 1].Id, // skip the "Default" one
                    EffectiveFrom = new DateTime(2024, 1, 1),
                    TenantId = tenantId,
                    CreatedBy = cb
                });
            }
            await context.SaveChangesAsync();
        }
    }
}
