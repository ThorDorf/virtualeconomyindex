namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>The routes of the share cards (architecture section 3.9).</summary>
public static class ShareCardPaths
{
    public const string ItemRoute = "/images/share-cards/{gameSlug:game}/items/{itemSlug}.png";
    public const string VariantRoute = "/images/share-cards/{gameSlug:game}/items/{itemSlug}/{variantSlug}.png";
    public const string CaseRoute = "/images/share-cards/{gameSlug:game}/cases/{containerSlug}.png";
    public const string HigherOrLowerRoute = "/images/share-cards/{gameSlug:game}/higher-or-lower/{result}.png";
    public const string ThisOrThatRoute = "/images/share-cards/this-or-that/{result}.png";
    public const string OnePriceIsALieRoute = "/images/share-cards/one-price-is-a-lie/{result}.png";
    public const string TradeOfferRoute = "/images/share-cards/trade-offer/{result}.png";
    public const string IndexRoute = "/images/share-cards/indexes/{indexSlug}.png";
}
