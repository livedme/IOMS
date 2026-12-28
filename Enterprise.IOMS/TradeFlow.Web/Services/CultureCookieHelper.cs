using Microsoft.AspNetCore.Localization;
using TradeFlow.Web.Localization;

namespace TradeFlow.Web.Services;

public static class CultureCookieHelper
{
    public static string Write(HttpContext context, string? culture)
    {
        var cultureName = SupportedCultures.Get(culture).Name;
        var cookieValue = CookieRequestCultureProvider.MakeCookieValue(
            new RequestCulture(cultureName, cultureName));

        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            cookieValue,
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Path = "/"
            });

        return cultureName;
    }
}
