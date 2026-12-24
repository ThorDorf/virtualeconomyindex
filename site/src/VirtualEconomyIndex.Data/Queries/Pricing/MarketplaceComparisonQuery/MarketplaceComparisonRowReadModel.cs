#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// One marketplace of the comparison. Every price carries the marketplace and its last confirmation time
/// (<c>marketplace_listing_summaries.last_seen_at_utc</c>, DATA-3).
/// </summary>
/// <param name="MarketplaceIdentifier">The marketplace's identifier.</param>
/// <param name="MarketplaceConnectorName">The name used in the configuration keys <c>Marketplaces:&lt;Name&gt;</c>.</param>
/// <param name="MarketplaceName">The marketplace's display name.</param>
/// <param name="MarketplaceSlug">The marketplace's slug.</param>
/// <param name="MarketplaceType">The kind of marketplace.</param>
/// <param name="ListedAsk">The lowest ask as listed on the marketplace.</param>
/// <param name="BuyerFeePercent">The confirmed buyer fee of <c>Marketplaces:&lt;Name&gt;:Fees</c>, or <c>null</c>.</param>
/// <param name="TotalBuyerPrice">What the buyer pays: the listed ask plus the buyer fee (PROD-1); <c>null</c> when the buyer fee is not confirmed. A Steam price already includes the fees, so it always has a total.</param>
/// <param name="Quantity">Listings available, when the marketplace gives it.</param>
/// <param name="HighestBuyOrderPrice">The highest buy order, when the marketplace gives it.</param>
/// <param name="SellerProceeds">What a seller receives for the listed ask after the seller fee; <c>null</c> below the Steam minimum or when the seller fee is not confirmed.</param>
/// <param name="IsFeeConfirmed">True when the fees have a verification date and a source address in configuration.</param>
/// <param name="ListingUrl">The deep link to the listing, when known.</param>
/// <param name="Freshness"><see cref="PriceFreshness.Current"/> or <see cref="PriceFreshness.Stale"/>; expired rows are never returned (PROD-5).</param>
/// <param name="ReportedAtUtc">When a player saw the price, for a source whose prices are uploaded by players; else <c>null</c>.</param>
/// <param name="SalesCountLast24Hours">The units sold in the last 24 hours, when the marketplace gives it.</param>
public sealed record MarketplaceComparisonRowReadModel(
    short MarketplaceIdentifier,
    string MarketplaceConnectorName,
    string MarketplaceName,
    string MarketplaceSlug,
    MarketplaceType MarketplaceType,
    PriceReadModel ListedAsk,
    decimal? BuyerFeePercent,
    PriceReadModel? TotalBuyerPrice,
    int? Quantity,
    PriceReadModel? HighestBuyOrderPrice,
    PriceReadModel? SellerProceeds,
    bool IsFeeConfirmed,
    string? ListingUrl,
    PriceFreshness Freshness,
    DateTime? ReportedAtUtc = null,
    int? SalesCountLast24Hours = null);
