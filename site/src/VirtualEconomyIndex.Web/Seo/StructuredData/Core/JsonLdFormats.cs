using System.Globalization;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

/// <summary>Invariant text formats for JSON-LD values.</summary>
public static class JsonLdFormats
{
    public static string Money(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    public static string Instant(DateTime utc) =>
        utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
