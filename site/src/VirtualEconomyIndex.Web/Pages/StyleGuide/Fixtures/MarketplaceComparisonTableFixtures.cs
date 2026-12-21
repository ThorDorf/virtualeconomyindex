using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the MarketplaceComparisonTable style guide entry (convention C5 of the DES task file). The clock is fixed at 16 Dec 2026, 14:05 UTC.</summary>
public static class MarketplaceComparisonTableFixtures
{
    /// <summary>The item of every case.</summary>
    public const string ItemName = "AK-47 | Redline (Field-Tested)";

    /// <summary>The methodology page of the price after fees.</summary>
    public const string MethodologyUrl = "/methodology/price/";

    private static readonly DateTimeOffset Fresh = new(2026, 12, 16, 14, 1, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Ageing = new(2026, 12, 16, 13, 20, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Stale = new(2026, 12, 16, 5, 5, 0, TimeSpan.Zero);

    /// <summary>Eight offers ordered by total buyer price, one of them an affiliate link.</summary>
    public static IReadOnlyList<MarketplaceOffer> EightOffers { get; } =
    [
        Offer("Skinport", 31.20m, 30.10m, 31.20m, 1204, Fresh),
        Offer("White.market", 31.05m, null, 31.36m, 87, Fresh),
        Offer("DMarket", 30.90m, 29.40m, 31.52m, 642, Fresh, isAffiliate: true),
        Offer("Waxpeer", 31.60m, 30.00m, 31.60m, 305, Ageing),
        Offer("BitSkins", 31.70m, null, 31.70m, 41, Fresh),
        Offer("Market.CSGO", 31.88m, 30.55m, 31.88m, 512, Ageing),
        Offer("CSFloat", 32.10m, 31.00m, 32.10m, 233, Fresh),
        Offer("Steam Community Market", 36.80m, 35.90m, 36.80m, 9880, Fresh),
    ];

    /// <summary>One offer.</summary>
    public static IReadOnlyList<MarketplaceOffer> OneOffer { get; } = [EightOffers[0]];

    /// <summary>An affiliate link and a plain link.</summary>
    public static IReadOnlyList<MarketplaceOffer> AffiliateAndPlain { get; } = [EightOffers[0], EightOffers[2]];

    /// <summary>The same offers with the affiliate flags swapped.</summary>
    public static IReadOnlyList<MarketplaceOffer> AffiliateSwapped { get; } =
        AffiliateAndPlain.Select(offer => offer with { IsAffiliate = !offer.IsAffiliate }).ToArray();

    /// <summary>A sponsored row that still sorts by price.</summary>
    public static IReadOnlyList<MarketplaceOffer> SponsoredRow { get; } = [EightOffers[0], EightOffers[1] with { IsSponsored = true }, EightOffers[6]];

    /// <summary>A stale row.</summary>
    public static IReadOnlyList<MarketplaceOffer> StaleRow { get; } = [EightOffers[0], EightOffers[3] with { ObservedAt = Stale }];

    /// <summary>Offers without a highest bid or a listings count.</summary>
    public static IReadOnlyList<MarketplaceOffer> MissingBid { get; } = [EightOffers[1], EightOffers[4] with { Listings = null }];

    /// <summary>No offer.</summary>
    public static IReadOnlyList<MarketplaceOffer> Empty { get; } = [];

    private static MarketplaceOffer Offer(string name, decimal lowestAsk, decimal? highestBid, decimal totalBuyerPrice, long listings, DateTimeOffset observedAt, bool isAffiliate = false)
    {
        var slug = name.ToLowerInvariant().Replace(' ', '-').Replace(".", "-", StringComparison.Ordinal);
        return new MarketplaceOffer(
            Name: name,
            ProfileUrl: "/marketplaces/" + slug + "/",
            LogoUrl: null,
            LowestAsk: lowestAsk,
            HighestBid: highestBid,
            TotalBuyerPrice: totalBuyerPrice,
            Listings: listings,
            ObservedAt: observedAt,
            OutboundUrl: "/go/" + slug + "/ak-47-redline/?placement=comparison-table",
            IsAffiliate: isAffiliate,
            IsSponsored: false);
    }
}
