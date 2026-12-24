namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// One eligible row of <c>marketplace_listing_summaries</c> (ING-030 step 3): the marketplace counts in the reference price and is
/// displayed, the lowest price is not null, the quantity is null or at least 1, and the row was seen within
/// <c>ReferencePrice:MaximumAgeMinutes</c>. <c>IsInGameExchange</c>: the price is that of a game's own exchange, in the currency of the game.
/// <c>IsSharedOffer</c>: the marketplace is one of <c>ReferencePrice:MarketplacesWithSharedOffers</c>.
/// </summary>
public sealed record ReferencePriceAskRow(
    int VariantIdentifier,
    short MarketplaceIdentifier,
    decimal LowestPrice,
    int? Quantity,
    decimal? HighestBuyOrderPrice,
    DateTime LastSeenAtUtc,
    bool IsInGameExchange = false,
    bool IsSharedOffer = false);
