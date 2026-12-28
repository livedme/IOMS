# Avancer IOMS -- .NET 10 Blazor Localization (English & Bengali)

**Purpose:** Reusable localization implementation for Avancer IOMS using
ASP.NET Core localization and `.resx` resource files.

**Supported cultures** - English: `en-US` - Bengali (Bangladesh):
`bn-BD`

**Recommended defaults** - Application fallback: `en-US` - Tenant
default: configurable (`en-US` or `bn-BD`) - User preference: overrides
tenant default

> This guide is an implementation blueprint. Adapt namespaces,
> `ApplicationDbContext`, `ApplicationUser`, Identity setup, and the
> existing `Program.cs` pipeline to your solution. Do not replace
> existing authentication, authorization, database, or MudBlazor
> configuration.

------------------------------------------------------------------------

## 1. Recommended project structure

``` text
AvancerIOMS/
├── Components/
│   ├── Layout/
│   │   └── MainLayout.razor
│   └── Shared/
│       └── LanguageSwitcher.razor
├── Localization/
│   ├── SharedResource.cs
│   ├── LocalizationService.cs
│   └── CultureSettings.cs
├── Resources/
│   ├── SharedResource.resx
│   └── SharedResource.bn-BD.resx
├── Entities/
│   └── UserProfile.cs
├── Services/
│   └── UserLanguageService.cs
├── Data/
│   └── ApplicationDbContext.cs
└── Program.cs
```

Use the same resource marker class for shared UI labels across modules.
Add page-specific resource classes only when a module has a large
vocabulary of its own.

## 2. Resource marker class

**Localization/SharedResource.cs**

``` csharp
namespace AvancerIOMS.Localization;

public sealed class SharedResource
{
}
```

## 3. Culture settings

**Localization/CultureSettings.cs**

``` csharp
namespace AvancerIOMS.Localization;

public static class CultureSettings
{
    public const string DefaultCulture = "en-US";

    public static readonly string[] SupportedCultures =
    [
        "en-US",
        "bn-BD"
    ];

    public static bool IsSupported(string? culture) =>
        culture is not null &&
        SupportedCultures.Contains(
            culture,
            StringComparer.OrdinalIgnoreCase);
}
```

## 4. Configure services and middleware

Merge the following into the existing `Program.cs`. Keep your existing
registrations and middleware.

``` csharp
using System.Globalization;
using AvancerIOMS.Localization;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// Localization resources are stored in the Resources folder.
builder.Services.AddLocalization(options =>
{
    options.ResourcesPath = "Resources";
});

builder.Services.AddScoped<LocalizationService>();

// Keep your existing Blazor, MudBlazor, Identity, EF Core,
// authorization and application-service registrations here.

var app = builder.Build();

var supportedCultures = CultureSettings.SupportedCultures
    .Select(name => new CultureInfo(name))
    .ToList();

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture =
        new RequestCulture(CultureSettings.DefaultCulture),

    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};

// Use the culture cookie as the persisted culture source.
// Add other providers only if your application requires them.
localizationOptions.RequestCultureProviders =
[
    new CookieRequestCultureProvider()
];

// Localization must run before endpoints/components that use culture.
app.UseRequestLocalization(localizationOptions);

// Culture-switch endpoint. The cookie is HttpOnly and is read on
// the next full request after the browser reloads.
app.MapGet("/culture/set",
    (string culture, string? returnUrl, HttpContext context) =>
{
    if (!CultureSettings.IsSupported(culture))
        return Results.BadRequest("Unsupported culture.");

    var cookieValue =
        CookieRequestCultureProvider.MakeCookieValue(
            new RequestCulture(culture));

    context.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        cookieValue,
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            Path = "/"
        });

    // Only allow local absolute paths; avoid open redirects.
    var safeReturnUrl =
        !string.IsNullOrWhiteSpace(returnUrl) &&
        returnUrl.StartsWith("/", StringComparison.Ordinal) &&
        !returnUrl.StartsWith("//", StringComparison.Ordinal) &&
        !returnUrl.StartsWith("/\\", StringComparison.Ordinal)
            ? returnUrl
            : "/";

    return Results.LocalRedirect(safeReturnUrl);
});

// Keep your existing middleware in the correct order.
// For example:
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Keep your existing endpoint mapping. Example for Blazor Web App:
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
```

If your application uses a different Blazor hosting model, retain its
existing endpoint mapping. Do not add duplicate authentication or
authorization middleware.

## 5. Create the resource files

Create these two files:

-   `Resources/SharedResource.resx` --- English values
-   `Resources/SharedResource.bn-BD.resx` --- Bengali values

Both files must contain the same resource keys. In Visual Studio, open
each `.resx` file and add the key under **Name** and its translated text
under **Value**.

### Starter translation dictionary

  ---------------------------------------------------------------------------------
  Key                     English                   Bengali
                          (`SharedResource.resx`)   (`SharedResource.bn-BD.resx`)
  ----------------------- ------------------------- -------------------------------
  AppName                 Avancer IOMS              Avancer IOMS

  Dashboard               Dashboard                 ড্যাশবোর্ড

  Products                Products                  পণ্য

  Purchasing              Purchasing                ক্রয়

  Inventory               Inventory                 মজুদ

  Warehouse               Warehouse                 গুদাম

  Sales                   Sales                     বিক্রয়

  POS                     Point of Sale             বিক্রয় কেন্দ্র

  Customers               Customers                 গ্রাহক

  Suppliers               Suppliers                 সরবরাহকারী

  Accounting              Accounting                হিসাবরক্ষণ

  JournalEntries          Journal Entries           জার্নাল এন্ট্রি

  ChartOfAccounts         Chart of Accounts         হিসাবের তালিকা

  Reports                 Reports                   প্রতিবেদন

  Users                   Users                     ব্যবহারকারী

  Settings                Settings                  সেটিংস

  Save                    Save                      সংরক্ষণ

  Cancel                  Cancel                    বাতিল

  Edit                    Edit                      সম্পাদনা

  Delete                  Delete                    মুছে ফেলুন

  AddNew                  Add New                   নতুন যোগ করুন

  Update                  Update                    হালনাগাদ

  Search                  Search                    অনুসন্ধান

  Filter                  Filter                    ফিল্টার

  Export                  Export                    এক্সপোর্ট

  Print                   Print                     প্রিন্ট

  Date                    Date                      তারিখ

  Status                  Status                    অবস্থা

  Amount                  Amount                    পরিমাণ

  Description             Description               বিবরণ

  ReferenceNumber         Reference Number          রেফারেন্স নম্বর

  Actions                 Actions                   কার্যক্রম

  Active                  Active                    সক্রিয়

  Inactive                Inactive                  নিষ্ক্রিয়

  Confirm                 Confirm                   নিশ্চিত করুন

  NoRecordsFound          No records found          কোনো তথ্য পাওয়া যায়নি

  Debit                   Debit                     ডেবিট

  Credit                  Credit                    ক্রেডিট

  JournalNumber           Journal Number            জার্নাল নম্বর

  JournalDate             Journal Date              জার্নাল তারিখ

  TotalDebit              Total Debit               মোট ডেবিট

  TotalCredit             Total Credit              মোট ক্রেডিট

  AddJournalLine          Add Journal Line          জার্নাল লাইন যোগ করুন

  PostJournal             Post Journal              জার্নাল পোস্ট করুন

  ReverseJournal          Reverse Journal           জার্নাল রিভার্স করুন
  ---------------------------------------------------------------------------------

Use consistent, reviewed Bengali accounting terminology throughout the
product. Some organizations may prefer terms such as "মজুত" instead of
"মজুদ"; select one terminology standard and apply it consistently.

## 6. Reusable localization service

**Localization/LocalizationService.cs**

``` csharp
using Microsoft.Extensions.Localization;

namespace AvancerIOMS.Localization;

public sealed class LocalizationService
{
    private readonly IStringLocalizer<SharedResource> _localizer;

    public LocalizationService(
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
    }

    public string Get(string key) => _localizer[key];

    public string Get(string key, params object[] arguments) =>
        _localizer[key, arguments];

    public LocalizedString this[string key] => _localizer[key];
}
```

Register it once:

``` csharp
builder.Services.AddScoped<LocalizationService>();
```

## 7. MudBlazor language switcher

**Components/Shared/LanguageSwitcher.razor**

``` razor
@using System.Globalization
@inject NavigationManager Navigation

<MudSelect T="string"
           Value="@CurrentCulture"
           ValueChanged="@ChangeLanguage"
           Variant="Variant.Outlined"
           Dense="true"
           Margin="Margin.Dense"
           Label="Language"
           Style="min-width: 145px">

    <MudSelectItem T="string" Value="@("en-US")">
        English
    </MudSelectItem>

    <MudSelectItem T="string" Value="@("bn-BD")">
        বাংলা
    </MudSelectItem>

</MudSelect>

@code {
    private string CurrentCulture =>
        CultureInfo.CurrentUICulture.Name;

    private void ChangeLanguage(string culture)
    {
        if (!CultureSettings.IsSupported(culture))
            return;

        var currentUri = new Uri(Navigation.Uri);
        var returnUrl = currentUri.PathAndQuery;

        var targetUrl =
            "/culture/set?culture=" +
            Uri.EscapeDataString(culture) +
            "&returnUrl=" +
            Uri.EscapeDataString(returnUrl);

        Navigation.NavigateTo(targetUrl, forceLoad: true);
    }
}
```

Add the namespace to `_Imports.razor` if required:

``` razor
@using AvancerIOMS.Localization
@using AvancerIOMS.Components.Shared
```

Place the switcher in your existing top navigation or
`MainLayout.razor`:

``` razor
<MudAppBar>
    <MudText Typo="Typo.h6">Avancer IOMS</MudText>
    <MudSpacer />
    <LanguageSwitcher />
</MudAppBar>
```

The full reload is intentional: the browser sends the updated culture
cookie on the new request, allowing ASP.NET Core to establish the
correct request culture.

## 8. Use translations in any Blazor page

Example: **JournalEntries.razor**

``` razor
@page "/accounting/journal-entries"
@inject LocalizationService L

<MudContainer MaxWidth="MaxWidth.ExtraLarge">

    <MudStack Row="true"
              AlignItems="AlignItems.Center"
              Justify="Justify.SpaceBetween">

        <MudText Typo="Typo.h5">
            @L["JournalEntries"]
        </MudText>

        <MudButton Color="Color.Primary"
                   Variant="Variant.Filled"
                   StartIcon="@Icons.Material.Filled.Add">
            @L["AddNew"]
        </MudButton>

    </MudStack>

    <MudTable Items="@JournalEntries">

        <HeaderContent>
            <MudTh>@L["JournalNumber"]</MudTh>
            <MudTh>@L["Date"]</MudTh>
            <MudTh>@L["Description"]</MudTh>
            <MudTh>@L["TotalDebit"]</MudTh>
            <MudTh>@L["TotalCredit"]</MudTh>
            <MudTh>@L["Status"]</MudTh>
            <MudTh>@L["Actions"]</MudTh>
        </HeaderContent>

        <RowTemplate Context="item">
            <MudTd>@item.JournalNumber</MudTd>
            <MudTd>@item.JournalDate.ToString("d")</MudTd>
            <MudTd>@item.Description</MudTd>
            <MudTd>@item.TotalDebit.ToString("N2")</MudTd>
            <MudTd>@item.TotalCredit.ToString("N2")</MudTd>
            <MudTd>@item.Status</MudTd>
            <MudTd>
                <MudButton Size="Size.Small">
                    @L["Edit"]
                </MudButton>
            </MudTd>
        </RowTemplate>

    </MudTable>

</MudContainer>

@code {
    // Replace with your actual view model and data-loading logic.
    private List<JournalEntryListItem> JournalEntries = [];
}
```

The `JournalEntryListItem` type above is a placeholder for your actual
page model. Translate status values separately rather than displaying
raw database codes.

## 9. Module-specific resources (optional)

For larger modules, separate their labels into page-specific resource
files.

Example:

``` text
Resources/
├── SharedResource.resx
├── SharedResource.bn-BD.resx
└── Pages/
    ├── JournalEntriesResource.resx
    ├── JournalEntriesResource.bn-BD.resx
    ├── ProductsResource.resx
    ├── ProductsResource.bn-BD.resx
    ├── InventoryResource.resx
    └── InventoryResource.bn-BD.resx
```

Create a marker class for a page resource:

``` csharp
namespace AvancerIOMS.Localization.Pages;

public sealed class JournalEntriesResource
{
}
```

Inject it in the page:

``` razor
@using Microsoft.Extensions.Localization
@using AvancerIOMS.Localization.Pages
@inject IStringLocalizer<JournalEntriesResource> JL

<MudText>@JL["JournalNumber"]</MudText>
```

With `ResourcesPath = "Resources"`, the resource file path and namespace
must match the marker class's namespace and name. Verify the generated
resource lookup when using nested folders/namespaces.

## 10. Persist user language preference

For a multi-tenant application, use this priority:

1.  Authenticated user's saved preference.
2.  Tenant's configured default culture.
3.  Application fallback (`en-US`).

### UserProfile entity

Adapt this to your existing user-profile model; avoid creating a
duplicate profile table if one already exists.

``` csharp
public class UserProfile
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = null!;

    public string? PreferredCulture { get; set; }
}
```

Add a tenant setting:

``` csharp
public string DefaultCulture { get; set; } = "en-US";
```

Add the corresponding `DbSet` to your existing context:

``` csharp
public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
```

Add a unique index for `UserId` if each user has one profile:

``` csharp
modelBuilder.Entity<UserProfile>()
    .HasIndex(x => x.UserId)
    .IsUnique();
```

If users can belong to multiple tenants, store the preference per
user-tenant membership instead of globally per user.

### UserLanguageService

This example assumes your solution has `ApplicationDbContext` and
ASP.NET Core Identity. Adapt the namespace and user model.

``` csharp
using Microsoft.EntityFrameworkCore;

public sealed class UserLanguageService
{
    private readonly ApplicationDbContext _db;

    public UserLanguageService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task SavePreferenceAsync(
        string userId,
        string culture,
        CancellationToken cancellationToken = default)
    {
        if (!AvancerIOMS.Localization.CultureSettings
                .IsSupported(culture))
        {
            throw new ArgumentException(
                "Unsupported culture.", nameof(culture));
        }

        var profile = await _db.UserProfiles
            .SingleOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);

        if (profile is null)
        {
            profile = new UserProfile
            {
                UserId = userId
            };

            _db.UserProfiles.Add(profile);
        }

        profile.PreferredCulture = culture;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetPreferenceAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.UserProfiles
            .Where(x => x.UserId == userId)
            .Select(x => x.PreferredCulture)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
```

Register:

``` csharp
builder.Services.AddScoped<UserLanguageService>();
```

### Apply preference after login

After successful authentication, resolve the user's preference. If none
exists, resolve the tenant's default culture. Validate the selected
culture against `CultureSettings.IsSupported`, write the culture cookie,
and then redirect to the application.

Do this in your existing login flow or authentication callback. Do not
trust a tenant ID or user ID supplied by the browser; derive them from
the authenticated identity and validated tenant context.

When the user changes language from the switcher, also save the new
preference to the database through an authenticated server-side
operation. The sample switcher above only changes the cookie; connect it
to your user-preference save operation if you want cross-device
persistence.

## 11. Date, number and currency formatting

Use the active culture for localized dates and numbers:

``` razor
@using System.Globalization

<MudText>
    @DateTime.Today.ToString("D", CultureInfo.CurrentCulture)
</MudText>

<MudText>
    @((1234567.50m).ToString("N2", CultureInfo.CurrentCulture))
</MudText>
```

For money, use the company's configured currency code. UI language must
not change the business currency.

``` csharp
private static string FormatMoney(
    decimal amount,
    string currencyCode)
{
    return $"{amount.ToString("N2", CultureInfo.CurrentCulture)} {currencyCode}";
}
```

If the product requires Bengali digits in every context, implement and
test a dedicated number-formatting policy. Do not assume every
culture/runtime combination formats every number exactly as your
business expects.

## 12. Validation messages

You can localize validation messages with resource-based
DataAnnotations.

Example:

``` csharp
using System.ComponentModel.DataAnnotations;

public class JournalEntryInput
{
    [Required(
        ErrorMessageResourceType = typeof(ValidationResource),
        ErrorMessageResourceName = "JournalDateRequired")]
    public DateTime? JournalDate { get; set; }
}
```

Create a marker class:

``` csharp
namespace AvancerIOMS.Localization;

public sealed class ValidationResource
{
}
```

Create matching resource files:

``` text
Resources/ValidationResource.resx
Resources/ValidationResource.bn-BD.resx
```

Add `JournalDateRequired` to both files with the appropriate English and
Bengali messages. Ensure the validation resource lookup is configured
correctly for your namespace and resource path.

## 13. Bengali fonts for PDFs and invoices

The browser can display Bengali when a suitable font is installed or
loaded. PDF generation is different: embed a Bengali-compatible font,
such as **Noto Sans Bengali**, in the PDF-generation pipeline.

Test: - Bengali text shaping and conjunct characters. - Invoice headers
and item descriptions. - Printed reports. - PDF text extraction and
copy/paste. - Font embedding in the generated PDF.

Do not assume that a font available on the developer's machine will
exist on the production server.

## 14. Database and business-data rules

-   Use Unicode-capable SQL Server columns (`nvarchar`) for Bengali
    user-entered content.
-   Keep IDs, account codes, transaction types and status codes
    language-neutral.
-   Translate labels at display time.
-   Do not store translated UI labels in operational transaction tables.
-   Keep language, currency, timezone and number-format preferences as
    separate settings.
-   Keep resource keys stable; changing a key requires updating every
    culture's resource file.

Example status display:

``` csharp
var statusKey = journal.Status switch
{
    "Draft" => "Draft",
    "Posted" => "Posted",
    "Cancelled" => "Cancelled",
    _ => "Unknown"
};

var displayStatus = L[statusKey];
```

Add `Draft`, `Posted`, `Cancelled`, and `Unknown` to both shared
resource files.

## 15. Testing checklist

-   [ ] Application starts with English when no culture cookie exists.
-   [ ] Switching to Bengali changes UI labels after reload.
-   [ ] Refreshing the page preserves the selected language.
-   [ ] Switching back to English works.
-   [ ] Unsupported culture values are rejected.
-   [ ] Tenant default is applied for a user without a saved preference.
-   [ ] User preference overrides tenant default.
-   [ ] User preference is saved server-side for cross-device use.
-   [ ] Journal Entries, POS, Inventory and Reports display translated
    labels.
-   [ ] Validation messages are translated.
-   [ ] Dates and numbers use the expected culture format.
-   [ ] Currency remains the company's configured currency.
-   [ ] Bengali PDFs render correctly with embedded fonts.
-   [ ] Interactive Blazor components behave correctly after a culture
    change.

------------------------------------------------------------------------

## Recommended implementation decisions

  Concern                   Avancer IOMS recommendation
  ------------------------- ------------------------------------------
  Framework                 .NET 10
  UI                        Blazor + MudBlazor
  Localization              ASP.NET Core Localization
  Resource format           `.resx`
  English culture           `en-US`
  Bengali culture           `bn-BD`
  Fallback                  `en-US`
  Persistence               Culture cookie + database preference
  Preference priority       User → Tenant → Application
  UI labels                 Shared resources
  Large module vocabulary   Optional page-specific resources
  Currency                  Company configuration
  Bengali PDF               Embedded Noto Sans Bengali or equivalent

**Implementation note:** Start with shared resources and the culture
cookie. Add database preference resolution in your login flow after the
basic switcher works. This keeps the first release small while
preserving a path to tenant-aware, multi-user localization.
