using Microsoft.EntityFrameworkCore;
using TradeFlow.Infrastructure.Data;

namespace TradeFlow.Infrastructure.Services;

/// <summary>
/// Base class that centralizes DbContext creation and enforces TenantId filtering.
/// All services inherit this – super-admin (TenantStatus.Base) bypasses tenant filter.
/// </summary>
public abstract class FactoryBaseService
{
    protected readonly IDbContextFactory<ApplicationDbContext> _factory;

    protected FactoryBaseService(IDbContextFactory<ApplicationDbContext> factory)
    {
        _factory = factory;
    }

    //protected async Task<int> GetCurrentTenantIdAsync() => _tenantContext == null ? 0 : await _tenantContext.GetTenantIdAsync();
    //protected async Task<bool> IsSuperAdminAsync() => _tenantContext != null && await _tenantContext.IsSuperAdminAsync();
    //protected async Task<int> RequireTenantIdAsync()
    //{
    //    var tid = await GetCurrentTenantIdAsync();
    //    if (tid == 0 && !await IsSuperAdminAsync())
    //        throw new UnauthorizedAccessException("TenantId is required. User is not associated with a tenant.");
    //    return tid;
    //}

    /// <summary>
    /// Resolve effective TenantId to pass to queries: null = system role (see all), 0 = unauthenticated seeder (see all), else tenant-scoped.
    /// Blazor callers should pass explicit tenantId via DTO/PagedRequest; this is fallback for services that rely on context.
    /// </summary>
    //protected async Task<int?> GetEffectiveTenantIdAsync(int? explicitTenantId = null)
    //{
    //    if (explicitTenantId.HasValue && explicitTenantId.Value != 0) return explicitTenantId;
    //    if (await IsSuperAdminAsync()) return null; // bypass filter
    //    var ctx = await GetCurrentTenantIdAsync();
    //    return ctx == 0 ? null : ctx; // seeder or unauthenticated – bypass during seeding
    //}

    private async Task ApplyTenantFilterAsync(ApplicationDbContext db, int? explicitTenantId = null)
    {
        var effective = await GetEffectiveTenantIdAsync(explicitTenantId);
        db.SetTenantId(effective);
    }

    protected async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action, int? explicitTenantId = null)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await ApplyTenantFilterAsync(db, explicitTenantId);
        return await action(db);
    }

    protected async Task WithDbAsync(Func<ApplicationDbContext, Task> action, int? explicitTenantId = null)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await ApplyTenantFilterAsync(db, explicitTenantId);
        await action(db);
    }

    protected async Task<ApplicationDbContext> CreateDbContextAsync(int? explicitTenantId = null)
    {
        var db = await _factory.CreateDbContextAsync();
        await ApplyTenantFilterAsync(db, explicitTenantId);
        return db;
    }

    protected Task<ApplicationDbContext> CreateDbContextWithoutTenantAsync() => _factory.CreateDbContextAsync();
}
