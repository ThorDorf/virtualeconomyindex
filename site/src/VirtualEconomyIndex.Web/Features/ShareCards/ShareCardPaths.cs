namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>The addresses of the share cards (architecture section 3.9).</summary>
public static class ShareCardPaths
{
    public const string ItemRoute = "/images/share-cards/{gameSlug:game}/items/{itemSlug}.png";
    public const string CaseRoute = "/images/share-cards/{gameSlug:game}/cases/{containerSlug}.png";
    public const string IndexRoute = "/images/share-cards/indexes/{indexSlug}.png";

    public static string ForItem(string gameSlug, string itemSlug) => $"/images/share-cards/{gameSlug}/items/{itemSlug}.png";

    public static string ForCase(string gameSlug, string containerSlug) => $"/images/share-cards/{gameSlug}/cases/{containerSlug}.png";

    public static string ForIndex(string indexSlug) => $"/images/share-cards/indexes/{indexSlug}.png";
}
