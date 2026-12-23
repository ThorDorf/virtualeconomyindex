namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>The routes of the share cards (architecture section 3.9).</summary>
public static class ShareCardPaths
{
    public const string ItemRoute = "/images/share-cards/{gameSlug:game}/items/{itemSlug}.png";
    public const string VariantRoute = "/images/share-cards/{gameSlug:game}/items/{itemSlug}/{variantSlug}.png";
    public const string CaseRoute = "/images/share-cards/{gameSlug:game}/cases/{containerSlug}.png";
    public const string IndexRoute = "/images/share-cards/indexes/{indexSlug}.png";
}
