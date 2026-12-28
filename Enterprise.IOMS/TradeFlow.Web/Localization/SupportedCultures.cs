using System.Globalization;

namespace TradeFlow.Web.Localization;

public static class SupportedCultures
{
    public const string English = "en-US";
    public const string Bengali = "bn-BD";

    public static readonly CultureInfo[] All =
    {
        Create(English),
        Create(Bengali)
    };

    public static CultureInfo Default => All[0];

    public static bool IsSupported(string? name) =>
        name is not null &&
        All.Any(culture => string.Equals(culture.Name, name, StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return English;
        }

        return name.StartsWith("bn", StringComparison.OrdinalIgnoreCase)
            ? Bengali
            : English;
    }

    public static CultureInfo Get(string? name) =>
        string.Equals(Normalize(name), Bengali, StringComparison.OrdinalIgnoreCase)
            ? All[1]
            : All[0];

    private static CultureInfo Create(string name)
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(name).Clone();
        culture.NumberFormat.CurrencySymbol = "\u09F3";
        return culture;
    }
}
