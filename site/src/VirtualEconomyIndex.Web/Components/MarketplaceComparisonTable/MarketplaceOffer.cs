namespace VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

/// <summary>One marketplace row of the comparison (task DES-053). Prices are United States dollars.</summary>
/// <param name="Name">The marketplace's display name.</param>
/// <param name="ProfileUrl">The marketplace profile page on this site, or null while it has none: the name is then plain text.</param>
/// <param name="LogoUrl">The 20 px logo, or null.</param>
/// <param name="LowestAsk">The lowest ask as listed, or null.</param>
/// <param name="HighestBid">The highest buy order, or null.</param>
/// <param name="TotalBuyerPrice">The lowest ask plus the marketplace's buyer fee (decision PROD-1), or null when that fee is not confirmed.</param>
/// <param name="Listings">Listings available, or null when the marketplace does not give it.</param>
/// <param name="ObservedAt">When the price was last confirmed (decision DATA-3).</param>
/// <param name="OutboundUrl">The address <c>IOutboundMarketplaceLinkBuilder</c> returned.</param>
/// <param name="IsAffiliate">True when the link is an affiliate link: <c>rel="sponsored nofollow noopener"</c> and a label.</param>
/// <param name="IsSponsored">True for a paid placement row: a "Sponsored" badge; it still sorts by price.</param>
public sealed record MarketplaceOffer(
    string Name,
    string? ProfileUrl,
    string? LogoUrl,
    decimal? LowestAsk,
    decimal? HighestBid,
    decimal? TotalBuyerPrice,
    long? Listings,
    DateTimeOffset ObservedAt,
    string OutboundUrl,
    bool IsAffiliate,
    bool IsSponsored);
