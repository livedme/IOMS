using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TradeFlow.Infrastructure.Data;
using TradeFlow.Web.Localization;

namespace TradeFlow.Web.Services;

public sealed class TenantCultureService
{
    private const string CacheKeyPrefix = "tenant-culture:";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly IMemoryCache _cache;

    public TenantCultureService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        IMemoryCache cache)
    {
        _dbFactory = dbFactory;
        _cache = cache;
    }

    public async Task<string> ResolveCultureAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
        {
            return SupportedCultures.English;
        }

        var cacheKey = CacheKeyPrefix + tenantId;
        if (_cache.TryGetValue(cacheKey, out string? cached)
            && SupportedCultures.IsSupported(cached))
        {
            return SupportedCultures.Normalize(cached);
        }

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var configuredCulture = await db.Tenants
            .AsNoTracking()
            .Where(tenant => tenant.Id == tenantId && !tenant.IsDeleted)
            .Select(tenant => tenant.DefaultCulture)
            .FirstOrDefaultAsync(cancellationToken);

        var culture = SupportedCultures.IsSupported(configuredCulture)
            ? SupportedCultures.Normalize(configuredCulture)
            : SupportedCultures.English;

        _cache.Set(cacheKey, culture, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = CacheDuration,
            Size = 1
        });
        return culture;
    }

    public void Invalidate(Guid tenantId)
    {
        if (tenantId != Guid.Empty)
        {
            _cache.Remove(CacheKeyPrefix + tenantId);
        }
    }

    public async Task<string> ApplyCultureAsync(
        HttpContext context,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var culture = await ResolveCultureAsync(tenantId, cancellationToken);
        CultureCookieHelper.Write(context, culture);
        return culture;
    }
}
