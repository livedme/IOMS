using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using TradeFlow.Web.Resources;

namespace TradeFlow.Web.Localization;

public sealed class AppLocalizer
{
    private static readonly ResourceManager ResourceManager =
        new("TradeFlow.Web.Resources.SharedResource", typeof(SharedResource).Assembly);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly Lazy<string> BengaliCatalogJson = new(CreateBengaliCatalogJson);

    private readonly IStringLocalizer<SharedResource> _localizer;

    public AppLocalizer(IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
    }

    public CultureInfo Culture => CultureInfo.CurrentUICulture;

    public string CurrentCultureName => SupportedCultures.Normalize(Culture.Name);

    public bool IsBengali =>
        string.Equals(CurrentCultureName, SupportedCultures.Bengali, StringComparison.OrdinalIgnoreCase);

    public string this[string? key] => Translate(key);

    public string Translate(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return key ?? string.Empty;
        }

        if (!IsBengali)
        {
            return key;
        }

        var value = _localizer[key].Value;
        return string.IsNullOrWhiteSpace(value) ? key : value;
    }

    public string Format(string key, params object?[] args) =>
        string.Format(Culture, Translate(key), args);

    public string GetClientCatalogJson() =>
        IsBengali ? BengaliCatalogJson.Value : "{}";

    private static string CreateBengaliCatalogJson()
    {
        var catalog = new Dictionary<string, string>(StringComparer.Ordinal);
        var resourceSet = ResourceManager.GetResourceSet(
            SupportedCultures.Get(SupportedCultures.Bengali),
            createIfNotExists: true,
            tryParents: true);

        if (resourceSet is not null)
        {
            foreach (DictionaryEntry entry in resourceSet)
            {
                if (entry.Key is string key && entry.Value is string value)
                {
                    catalog[key] = value;
                }
            }
        }

        return JsonSerializer.Serialize(catalog, JsonOptions)
            .Replace("</", "<\\/", StringComparison.Ordinal);
    }
}
