using System.Data;
using Microsoft.EntityFrameworkCore;
using TradeFlow.Application.DTOs;
using TradeFlow.Application.Interfaces;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.Data;

namespace TradeFlow.Infrastructure.Services;

public sealed class SystemMaintenanceService : ISystemMaintenanceService
{
    private const string DeleteClearableTablesSql = """
        DECLARE @keep TABLE (table_name sysname PRIMARY KEY);

        INSERT INTO @keep (table_name)
        VALUES
            (N'AspNetUsers'),
            (N'AspNetRoles'),
            (N'AspNetUserRoles'),
            (N'AspNetUserClaims'),
            (N'AspNetUserLogins'),
            (N'AspNetUserTokens'),
            (N'AspNetRoleClaims'),
            (N'Tenants'),
            (N'TenantSetting'),
            (N'__EFMigrationsHistory');

        DECLARE @deleteSql nvarchar(max) = N'';

        SELECT @deleteSql += N'DELETE FROM ' + QUOTENAME(OBJECT_SCHEMA_NAME(t.object_id)) + N'.'
            + QUOTENAME(t.name) + N';' + CHAR(10)
        FROM sys.tables t
        WHERE t.is_ms_shipped = 0
          AND NOT EXISTS (SELECT 1 FROM @keep k WHERE k.table_name = t.name);

        EXEC sp_executesql @deleteSql;

        DELETE FROM [TenantSetting]
        WHERE [TenantId] NOT IN (SELECT [Id] FROM [Tenants] WHERE [TenantStatus] = 0);

        DELETE FROM [Tenants] WHERE [TenantStatus] <> 0;

        DELETE FROM [AspNetUserRoles]
        WHERE [RoleId] NOT IN (SELECT [Id] FROM [AspNetRoles] WHERE [Name] IN (N'SystemAdmin', N'SuperAdmin'));

        DELETE FROM [AspNetUserClaims]
        WHERE [UserId] NOT IN (
            SELECT ur.[UserId] FROM [AspNetUserRoles] ur
            JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
            WHERE r.[Name] IN (N'SystemAdmin', N'SuperAdmin'));

        DELETE FROM [AspNetUserLogins]
        WHERE [UserId] NOT IN (
            SELECT ur.[UserId] FROM [AspNetUserRoles] ur
            JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
            WHERE r.[Name] IN (N'SystemAdmin', N'SuperAdmin'));

        DELETE FROM [AspNetUserTokens]
        WHERE [UserId] NOT IN (
            SELECT ur.[UserId] FROM [AspNetUserRoles] ur
            JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
            WHERE r.[Name] IN (N'SystemAdmin', N'SuperAdmin'));

        DELETE FROM [AspNetUsers]
        WHERE [Id] NOT IN (
            SELECT ur.[UserId] FROM [AspNetUserRoles] ur
            JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
            WHERE r.[Name] IN (N'SystemAdmin', N'SuperAdmin'));

        DELETE FROM [AspNetRoleClaims]
        WHERE [RoleId] NOT IN (SELECT [Id] FROM [AspNetRoles] WHERE [Name] IN (N'SystemAdmin', N'SuperAdmin'));

        DELETE FROM [AspNetRoles] WHERE [Name] NOT IN (N'SystemAdmin', N'SuperAdmin');
        """;

    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ITenantCache _tenantCache;
    private readonly ITenantProvider _tenantProvider;

    public SystemMaintenanceService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ITenantCache tenantCache,
        ITenantProvider tenantProvider)
    {
        _dbFactory = dbFactory;
        _tenantCache = tenantCache;
        _tenantProvider = tenantProvider;
    }

    public async Task ClearDataAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.DisableAuditLogging = true;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.Database.ExecuteSqlRawAsync(DisableForeignKeysSql, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(DeleteClearableTablesSql, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(EnableForeignKeysSql, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        await _tenantCache.ClearAllAsync(cancellationToken);
    }

    public async Task<int> SetupDefaultAccountsAsync(CancellationToken cancellationToken = default) =>
        await SetupDefaultFeatureAsync(ChartOfAccountsKey, cancellationToken);

    public async Task<IReadOnlyList<DefaultFeatureDto>> GetDefaultFeaturesAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = await _tenantProvider.GetTenantId();
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var accountCount = await db.ChartOfAccounts.IgnoreQueryFilters()
            .CountAsync(a => a.TenantId == tenantId, cancellationToken);
        var currencyCount = await db.Currencies.IgnoreQueryFilters()
            .CountAsync(c => c.TenantId == tenantId, cancellationToken);
        var uomCount = await db.UnitsOfMeasure.IgnoreQueryFilters()
            .CountAsync(u => u.TenantId == tenantId, cancellationToken);
        var warehouseCount = await db.Warehouses.IgnoreQueryFilters()
            .CountAsync(w => w.TenantId == tenantId, cancellationToken);
        var categoryCount = await db.Categories.IgnoreQueryFilters()
            .CountAsync(c => c.TenantId == tenantId, cancellationToken);
        var taxCount = await db.TaxRates.IgnoreQueryFilters()
            .CountAsync(t => t.TenantId == tenantId, cancellationToken);

        return
        [
            BuildFeature(ChartOfAccountsKey, "Default Chart of Accounts",
                "System chart of accounts and account mappings used for posting transactions.",
                accountCount),
            BuildFeature(CurrenciesKey, "Default Currency",
                "Adds a base currency (US Dollar) when the workspace has none.",
                currencyCount),
            BuildFeature(UnitsOfMeasureKey, "Default Units of Measure",
                "Adds the standard units: Each, Box, Carton, Kilogram, and Liter.",
                uomCount),
            BuildFeature(WarehousesKey, "Default Warehouse",
                "Creates the main warehouse (WH-001) when none exists.",
                warehouseCount),
            BuildFeature(CategoriesKey, "Default Product Category",
                "Creates the General product category when none exists.",
                categoryCount),
            BuildFeature(TaxesKey, "Default Tax Setup",
                "Creates the default tax jurisdiction and Standard VAT rate.",
                taxCount),
        ];
    }

    public async Task<int> SetupDefaultFeatureAsync(string key, CancellationToken cancellationToken = default)
    {
        var tenantId = await _tenantProvider.GetTenantId();
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var added = key switch
        {
            ChartOfAccountsKey => await DefaultChartOfAccountSeeder.EnsureSeededAsync(db, tenantId, cancellationToken),
            CurrenciesKey => await SeedDefaultCurrencyAsync(db, tenantId, cancellationToken),
            UnitsOfMeasureKey => await SeedDefaultUnitsOfMeasureAsync(db, tenantId, cancellationToken),
            WarehousesKey => await SeedDefaultWarehouseAsync(db, tenantId, cancellationToken),
            CategoriesKey => await SeedDefaultCategoryAsync(db, tenantId, cancellationToken),
            TaxesKey => await SeedDefaultTaxesAsync(db, tenantId, cancellationToken),
            _ => throw new ArgumentException($"Unknown default feature '{key}'.", nameof(key))
        };

        await _tenantCache.ClearAllAsync(cancellationToken);
        return added;
    }

    private const string ClearableTablesSql = """
        SELECT t.name AS TableName, ISNULL(SUM(p.rows), 0) AS [RowCount]
        FROM sys.tables t
        LEFT JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
        WHERE t.is_ms_shipped = 0
          AND t.name NOT IN (
              N'__EFMigrationsHistory')
        GROUP BY t.name
        ORDER BY t.name;
        """;

    private const string DisableForeignKeysSql = """
        DECLARE @disableSql nvarchar(max) = N'';
        SELECT @disableSql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.'
            + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' NOCHECK CONSTRAINT ALL;' + CHAR(10)
        FROM sys.foreign_keys;
        EXEC sp_executesql @disableSql;
        """;

    private const string EnableForeignKeysSql = """
        DECLARE @enableSql nvarchar(max) = N'';
        SELECT @enableSql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.'
            + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' WITH NOCHECK CHECK CONSTRAINT ALL;' + CHAR(10)
        FROM sys.foreign_keys;
        EXEC sp_executesql @enableSql;
        """;

    public async Task<IReadOnlyList<ClearableTableDto>> GetClearableTablesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var connection = db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = ClearableTablesSql;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var tables = new List<ClearableTableDto>();
            while (await reader.ReadAsync(cancellationToken))
            {
                tables.Add(new ClearableTableDto
                {
                    TableName = reader.GetString(0),
                    RowCount = reader.IsDBNull(1) ? 0 : Convert.ToInt64(reader.GetValue(1))
                });
            }
            return tables;
        }
        finally
        {
            if (shouldClose)
                await connection.CloseAsync();
        }
    }

    public async Task ClearSelectedTablesAsync(IEnumerable<string> tableNames, CancellationToken cancellationToken = default)
    {
        var requested = tableNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (requested.Count == 0)
            return;

        var clearable = (await GetClearableTablesAsync(cancellationToken))
            .Select(table => table.TableName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targets = requested.Where(clearable.Contains).ToList();
        if (targets.Count == 0)
            return;

        var deleteStatements = string.Join(Environment.NewLine,
            targets.Select(BuildDeleteStatement));

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.DisableAuditLogging = true;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.Database.ExecuteSqlRawAsync(DisableForeignKeysSql, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(deleteStatements, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(EnableForeignKeysSql, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        await _tenantCache.ClearAllAsync(cancellationToken);
    }

    private const string PreservedUserIdsSql = """
        SELECT ur.[UserId] FROM [AspNetUserRoles] ur
        JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
        WHERE r.[Name] IN (N'SystemAdmin', N'SuperAdmin')
        """;

    private static string BuildDeleteStatement(string tableName)
    {
        if (tableName.Equals("Tenants", StringComparison.OrdinalIgnoreCase))
            return "DELETE FROM [Tenants] WHERE [TenantStatus] <> 0;";

        if (tableName.Equals("TenantSetting", StringComparison.OrdinalIgnoreCase))
            return "DELETE FROM [TenantSetting] WHERE [TenantId] NOT IN (SELECT [Id] FROM [Tenants] WHERE [TenantStatus] = 0);";

        if (tableName.Equals("AspNetUsers", StringComparison.OrdinalIgnoreCase))
            return $"""
                DELETE FROM [AspNetUserRoles] WHERE [UserId] NOT IN ({PreservedUserIdsSql});
                DELETE FROM [AspNetUserClaims] WHERE [UserId] NOT IN ({PreservedUserIdsSql});
                DELETE FROM [AspNetUserLogins] WHERE [UserId] NOT IN ({PreservedUserIdsSql});
                DELETE FROM [AspNetUserTokens] WHERE [UserId] NOT IN ({PreservedUserIdsSql});
                DELETE FROM [AspNetUsers] WHERE [Id] NOT IN ({PreservedUserIdsSql});
                """;

        if (tableName.Equals("AspNetRoles", StringComparison.OrdinalIgnoreCase))
            return """
                DELETE FROM [AspNetUserRoles]
                WHERE [RoleId] NOT IN (SELECT [Id] FROM [AspNetRoles] WHERE [Name] IN (N'SystemAdmin', N'SuperAdmin'));
                DELETE FROM [AspNetRoleClaims]
                WHERE [RoleId] NOT IN (SELECT [Id] FROM [AspNetRoles] WHERE [Name] IN (N'SystemAdmin', N'SuperAdmin'));
                DELETE FROM [AspNetRoles] WHERE [Name] NOT IN (N'SystemAdmin', N'SuperAdmin');
                """;

        if (tableName.Equals("AspNetUserRoles", StringComparison.OrdinalIgnoreCase))
            return """
                DELETE FROM [AspNetUserRoles]
                WHERE [RoleId] NOT IN (SELECT [Id] FROM [AspNetRoles] WHERE [Name] IN (N'SystemAdmin', N'SuperAdmin'));
                """;

        if (tableName.Equals("AspNetRoleClaims", StringComparison.OrdinalIgnoreCase))
            return """
                DELETE FROM [AspNetRoleClaims]
                WHERE [RoleId] NOT IN (SELECT [Id] FROM [AspNetRoles] WHERE [Name] IN (N'SystemAdmin', N'SuperAdmin'));
                """;

        if (tableName.Equals("AspNetUserClaims", StringComparison.OrdinalIgnoreCase))
            return $"DELETE FROM [AspNetUserClaims] WHERE [UserId] NOT IN ({PreservedUserIdsSql});";

        if (tableName.Equals("AspNetUserLogins", StringComparison.OrdinalIgnoreCase))
            return $"DELETE FROM [AspNetUserLogins] WHERE [UserId] NOT IN ({PreservedUserIdsSql});";

        if (tableName.Equals("AspNetUserTokens", StringComparison.OrdinalIgnoreCase))
            return $"DELETE FROM [AspNetUserTokens] WHERE [UserId] NOT IN ({PreservedUserIdsSql});";

        return $"DELETE FROM [{tableName.Replace("]", "]]")}];";
    }

    private const string ChartOfAccountsKey = "chart-of-accounts";
    private const string CurrenciesKey = "currencies";
    private const string UnitsOfMeasureKey = "units-of-measure";
    private const string WarehousesKey = "warehouses";
    private const string CategoriesKey = "categories";
    private const string TaxesKey = "taxes";

    private static DefaultFeatureDto BuildFeature(string key, string name, string description, int existingCount) => new()
    {
        Key = key,
        Name = name,
        Description = description,
        IsConfigured = existingCount > 0,
        ExistingCount = existingCount
    };

    private static async Task<int> SeedDefaultCurrencyAsync(
        ApplicationDbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (await context.Currencies.IgnoreQueryFilters().AnyAsync(c => c.TenantId == tenantId, cancellationToken))
            return 0;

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
        await context.SaveChangesAsync(cancellationToken);
        return 1;
    }

    private static async Task<int> SeedDefaultUnitsOfMeasureAsync(
        ApplicationDbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (await context.UnitsOfMeasure.IgnoreQueryFilters().AnyAsync(u => u.TenantId == tenantId, cancellationToken))
            return 0;

        context.UnitsOfMeasure.AddRange(
            new UnitOfMeasure { Name = "Each", Abbreviation = "ea", IsBaseUnit = true, TenantId = tenantId, CreatedBy = "system" },
            new UnitOfMeasure { Name = "Box", Abbreviation = "box", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" },
            new UnitOfMeasure { Name = "Carton", Abbreviation = "ctn", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" },
            new UnitOfMeasure { Name = "Kilogram", Abbreviation = "kg", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" },
            new UnitOfMeasure { Name = "Liter", Abbreviation = "L", IsBaseUnit = false, TenantId = tenantId, CreatedBy = "system" });
        await context.SaveChangesAsync(cancellationToken);
        return 5;
    }

    private static async Task<int> SeedDefaultWarehouseAsync(
        ApplicationDbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (await context.Warehouses.IgnoreQueryFilters().AnyAsync(w => w.TenantId == tenantId, cancellationToken))
            return 0;

        context.Warehouses.Add(new Warehouse
        {
            Name = "Main Warehouse",
            Code = "WH-001",
            Location = "Default Location",
            TenantId = tenantId,
            CreatedBy = "system"
        });
        await context.SaveChangesAsync(cancellationToken);
        return 1;
    }

    private static async Task<int> SeedDefaultCategoryAsync(
        ApplicationDbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (await context.Categories.IgnoreQueryFilters().AnyAsync(c => c.TenantId == tenantId, cancellationToken))
            return 0;

        context.Categories.Add(new Category
        {
            Name = "General",
            Description = "Default product category",
            TenantId = tenantId,
            CreatedBy = "system"
        });
        await context.SaveChangesAsync(cancellationToken);
        return 1;
    }

    private static async Task<int> SeedDefaultTaxesAsync(
        ApplicationDbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (await context.TaxJurisdictions.IgnoreQueryFilters().AnyAsync(t => t.TenantId == tenantId, cancellationToken))
            return 0;

        var jurisdiction = new TaxJurisdiction
        {
            Name = "Default",
            Code = "DEF",
            Country = "US",
            TenantId = tenantId,
            CreatedBy = "system"
        };
        context.TaxJurisdictions.Add(jurisdiction);
        await context.SaveChangesAsync(cancellationToken);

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
        await context.SaveChangesAsync(cancellationToken);
        return 2;
    }
}
