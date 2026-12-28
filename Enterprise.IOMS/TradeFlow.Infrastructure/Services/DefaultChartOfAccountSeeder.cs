using Microsoft.EntityFrameworkCore;
using TradeFlow.Application.Accounting;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.Data;
using TradeFlow.Shared.Constants;

namespace TradeFlow.Infrastructure.Services;

public static class DefaultChartOfAccountSeeder
{
    public static async Task<int> EnsureSeededAsync(
        ApplicationDbContext context,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var existingAccountCodes = await context.ChartOfAccounts.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId)
            .Select(a => a.Code)
            .ToListAsync(cancellationToken);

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
        {
            context.ChartOfAccounts.AddRange(missingAccounts);
            await context.SaveChangesAsync(cancellationToken);
        }

        var tenantAccounts = await context.ChartOfAccounts.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId)
            .Select(a => new { a.Code, a.Id })
            .ToListAsync(cancellationToken);

        var accountByCode = tenantAccounts
            .GroupBy(a => a.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
        var codeByAccountId = tenantAccounts
            .GroupBy(a => a.Id)
            .ToDictionary(g => g.Key, g => g.First().Code);

        var existingMappings = await context.AccountMappings.IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var existingMappingKeys = existingMappings
            .Select(m => (m.TransactionType, Key: NormalizeKey(m.MappingKey)))
            .ToHashSet();

        foreach (var definition in AccountMappingCatalogue.All)
        {
            var normalizedKey = NormalizeKey(definition.MappingKey);
            var existing = existingMappings.FirstOrDefault(m =>
                m.TransactionType == definition.TransactionType &&
                NormalizeKey(m.MappingKey) == normalizedKey);
            if (existing != null)
            {
                var legacyCode = AccountMappingCatalogue.LegacyDefaultAccountCode(definition);
                var currentCode = AccountMappingCatalogue.DefaultAccountCode(definition);
                if (!string.Equals(legacyCode, currentCode, StringComparison.OrdinalIgnoreCase)
                    && codeByAccountId.TryGetValue(existing.ChartOfAccountId, out var existingCode)
                    && string.Equals(existingCode, legacyCode, StringComparison.OrdinalIgnoreCase)
                    && accountByCode.TryGetValue(currentCode, out var remappedAccountId))
                {
                    existing.ChartOfAccountId = remappedAccountId;
                }
                continue;
            }

            if (!existingMappingKeys.Add((definition.TransactionType, normalizedKey)))
                continue;

            if (!accountByCode.TryGetValue(AccountMappingCatalogue.DefaultAccountCode(definition), out var accountId))
                continue;

            context.AccountMappings.Add(new AccountMapping
            {
                TransactionType = definition.TransactionType,
                MappingKey = definition.MappingKey.Trim(),
                ChartOfAccountId = accountId,
                TenantId = tenantId,
                IsActive = true,
                CreatedBy = "system"
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        return missingAccounts.Count;
    }

    private static string NormalizeKey(string? key) =>
        (key ?? string.Empty).Trim().ToUpperInvariant();
}
