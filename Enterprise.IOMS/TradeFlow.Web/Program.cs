using Avancer.License.Models;
using Avancer.License.Wrapper;
using TradeFlow.Application;
using TradeFlow.Domain.Entities;
using TradeFlow.Infrastructure;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using MudBlazor.Services;
using System.Globalization;
using System.Threading.RateLimiting;
using TradeFlow.Shared.Constants;
using TradeFlow.Web.Components;
using TradeFlow.Web.Components.Account;
using TradeFlow.Web.Localization;
using TradeFlow.Web.Middleware;
using TradeFlow.Web.Services;

var builder = WebApplication.CreateBuilder(args);

CultureInfo.DefaultThreadCurrentCulture = SupportedCultures.Default;
CultureInfo.DefaultThreadCurrentUICulture = SupportedCultures.Default;

builder.Services.AddLocalization();
builder.Services.AddSingleton<AppLocalizer>();
builder.Services.AddScoped<TenantCultureService>();

// Add MudBlazor
builder.Services.AddMudServices();

// Email service
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

// Server-side document rendering (PrintDocumentBody -> HTML string for client-side PDF/print)
builder.Services.AddScoped<IPrintDocumentRenderer, PrintDocumentRenderer>();

// Add Infrastructure (DbContext, Identity, Repository, TenantProvider, caching)
builder.Services.AddInfrastructure(builder.Configuration);

// Add Application Services (AutoMapper, all business services)
builder.Services.AddApplication();

// Avancer License SDK: resolve the API endpoint from configuration and keep a single
// validator for the lifetime of the app. The gate middleware renders HTML in C# before
// Blazor starts, so everything it needs must come from the root service provider.
builder.Services.Configure<LicenseSettings>(builder.Configuration.GetSection(LicenseSettings.SectionName));

var licenseValidationOptions = new LicenseValidationOptions
{
    BaseUrl = builder.Configuration.GetValue<string>("License:ApiUrl") ?? KeySetting.DefaultApiUrl,
    Timeout = TimeSpan.FromSeconds(10)
};

builder.Services.AddSingleton(licenseValidationOptions);
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ILicenseValidation>(serviceProvider =>
    new LicenseValidation(
        serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("LicenseValidation"),
        licenseValidationOptions));

builder.Services.AddScoped<LicenseTenantSynchronizer>();
builder.Services.AddAntiforgery();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// No FallbackPolicy here on purpose. A blanket RequireAuthenticatedUser fallback is also applied
// to the Blazor *endpoint* by the endpoint authorization conventions, which would make
// /Account/Login itself require authentication. The Identity cookie handler then challenges that
// request and redirects to /Account/Login?ReturnUrl=... forever.
//
// Pages are gated explicitly instead: every routable component under Components/Pages carries
// [Authorize] (admin pages use the Administrator policy), and Components/Account/Pages/Manage
// imports [Authorize] via its _Imports.razor. The anonymous /Account sign-in pages are left
// untouched.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.Administrator, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(Roles.TenantAdmin, Roles.SystemAdmin, Roles.SuperAdmin));

    options.AddPolicy(AuthorizationPolicies.PlatformAdministrator, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(Roles.SystemAdmin, Roles.SuperAdmin));

    options.AddPolicy(AuthorizationPolicies.Manager, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(Roles.TenantAdmin, Roles.SystemAdmin, Roles.SuperAdmin, Roles.SystemManager, Roles.SystemFinanceManager));
});

builder.Services.AddDatabaseDeveloperPageExceptionFilter(); 

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

// Throttle credential endpoints so the Identity lockout counters are not the only defence
// against password spraying.
//
// The limiter is partitioned by client IP rather than left as a single global bucket: an
// unpartitioned fixed window of 10/minute would mean one attacker exhausts the budget and locks
// out every legitimate user behind the same gateway.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);

    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

//Apply pending migrations and seed roles, users, and reference data (idempotent).
//using (var seedScope = app.Services.CreateScope())
//{
//    await TradeFlow.Infrastructure.Identity.SeedData.UpdateCOASeed(seedScope.ServiceProvider);
//}

// Behind IIS / Nginx / a cloud load balancer the app sees the proxy's scheme and IP,
// not the client's. Without this, UseHttpsRedirection 307-redirects the SignalR
// negotiate/post requests (killing the Blazor circuit with "connection closed" on the
// client) and the rate limiter partitions by the proxy's IP instead of the client's.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(SupportedCultures.English),
    SupportedCultures = SupportedCultures.All,
    SupportedUICultures = SupportedCultures.All,
    RequestCultureProviders = new IRequestCultureProvider[]
    {
        new TenantRequestCultureProvider(),
        new CookieRequestCultureProvider()
    }
};
app.UseAuthentication();
app.UseRequestLocalization(localizationOptions);
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionLoggingMiddleware>();

app.UseRateLimiter();

app.UseAntiforgery();

// Gate every server-rendered page behind the Avancer license check. Invalid, expired,
// and inactive licenses are stopped here with a C#-rendered banner page.
app.UseMiddleware<LicenseMiddleware>();

app.MapGet("/culture/set", (string? culture, string? redirect, string? returnUrl, HttpContext context) =>
{
    if (!SupportedCultures.IsSupported(culture))
    {
        return Results.BadRequest("Unsupported culture.");
    }

    CultureCookieHelper.Write(context, culture);

    var target = FirstLocalUrl(redirect, returnUrl);
    return Results.LocalRedirect(target);
});

static string FirstLocalUrl(params string?[] candidates)
{
    foreach (var candidate in candidates)
    {
        if (!string.IsNullOrWhiteSpace(candidate)
            && candidate.StartsWith('/')
            && !candidate.StartsWith("//", StringComparison.Ordinal)
            && !candidate.StartsWith("/\\", StringComparison.Ordinal))
        {
            return candidate;
        }
    }

    return "/";
}

app.MapStaticAssets();

var razorComponents = app.MapRazorComponents<App>();

// A Blazor EditForm posts back to its own route, so a sign-in attempt arrives at the
// /Account/Login *page* endpoint rather than at the Identity endpoint group. Attach the same
// limiter to those pages, otherwise the throttle would only cover external login and the page
// posts would slip past it.
razorComponents.Add(endpointBuilder =>
{
    if (endpointBuilder is RouteEndpointBuilder routeBuilder
        && routeBuilder.RoutePattern.RawText is { } route
        && route.StartsWith("/Account", StringComparison.OrdinalIgnoreCase))
    {
        endpointBuilder.Metadata.Add(new EnableRateLimitingAttribute("auth"));
    }
});

razorComponents.AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();
