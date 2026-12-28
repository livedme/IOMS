using TradeFlow.Application.DTOs;

namespace TradeFlow.Application.Interfaces;

public interface ISystemMaintenanceService
{
    /// <summary>
    /// Deletes every record from the database except users, tenants, and the tables required for
    /// authentication and EF Core migrations.
    /// </summary>
    Task ClearDataAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates any missing default chart-of-account entries and account mappings for the current
    /// tenant. Returns the number of accounts that were added.
    /// </summary>
    Task<int> SetupDefaultAccountsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the default workspace setup items for the current tenant along with their status.
    /// </summary>
    Task<IReadOnlyList<DefaultFeatureDto>> GetDefaultFeaturesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Installs a default workspace setup item for the current tenant. Returns the number of
    /// records that were added.
    /// </summary>
    Task<int> SetupDefaultFeatureAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the tenant data tables that can be cleared, together with their row counts.
    /// </summary>
    Task<IReadOnlyList<ClearableTableDto>> GetClearableTablesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes all rows from the selected data tables.
    /// </summary>
    Task ClearSelectedTablesAsync(IEnumerable<string> tableNames, CancellationToken cancellationToken = default);
}
