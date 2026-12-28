using Microsoft.AspNetCore.Localization;
using TradeFlow.Web.Services;

namespace TradeFlow.Web.Localization;

public sealed class TenantRequestCultureProvider : IRequestCultureProvider
{
    public async Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        if (httpContext.User.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var tenantClaim = httpContext.User.FindFirst("TenantId")?.Value;
        if (!Guid.TryParse(tenantClaim, out var tenantId) || tenantId == Guid.Empty)
        {
            return null;
        }

        try
        {
            var cultureService = httpContext.RequestServices.GetService<TenantCultureService>();
            if (cultureService is null)
            {
                return null;
            }

            var culture = await cultureService.ResolveCultureAsync(tenantId, httpContext.RequestAborted);
            return new ProviderCultureResult(culture, culture);
        }
        catch (Exception ex)
        {
            var logger = httpContext.RequestServices
                .GetService<ILogger<TenantRequestCultureProvider>>();
            logger?.LogWarning(ex, "Unable to resolve the tenant culture; falling back to the next provider.");
            return null;
        }
    }
}
