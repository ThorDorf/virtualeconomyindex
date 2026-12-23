namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

public static class PriceHistoryPaths
{
    /// <summary>The slug of the page about all items together.</summary>
    public const string AllItems = "all-items";

    public static string Wall(string gameSlug) => $"/{gameSlug}/price-history/";

    public static string Detail(string gameSlug, string slug) => $"/{gameSlug}/price-history/{slug}/";
}
