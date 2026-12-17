using System.Globalization;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>Cache tags of architecture section 3.3, shared by the output cache and the query cache.</summary>
public static class CacheTags
{
    public const string Home = "home";
    public const string PricesAll = "prices:all";
    public const string Content = "content";
    public const string Sitemap = "sitemap";
    public const string ExchangeRates = "exchange-rates";

    public static string Game(short gameIdentifier) => Format("game", gameIdentifier);

    public static string Prices(short gameIdentifier) => Format("prices", gameIdentifier);

    public static string Catalogue(short gameIdentifier) => Format("catalogue", gameIdentifier);

    public static string Item(int itemIdentifier) => Format("item", itemIdentifier);

    public static string Marketplace(short marketplaceIdentifier) => Format("marketplace", marketplaceIdentifier);

    public static string Index(short indexIdentifier) => Format("index", indexIdentifier);

    private static string Format(string prefix, int identifier) =>
        string.Create(CultureInfo.InvariantCulture, $"{prefix}:{identifier}");
}
