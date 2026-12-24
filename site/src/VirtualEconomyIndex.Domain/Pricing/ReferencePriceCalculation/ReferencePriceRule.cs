namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// Thresholds of the reference price (decision PROD-4). The caller builds it from the
/// configuration section <c>ReferencePrice</c> (architecture section 8).
/// </summary>
/// <param name="MaximumAge">An ask last seen longer ago than this is not eligible.</param>
/// <param name="OutlierFactor">An ask above factor × median or below median ÷ factor is excluded; at least 1.</param>
/// <param name="TwoAskFactor">Of exactly 2 asks, the higher is excluded when it is above this factor × the lower; at least 1.</param>
/// <param name="MinimumMarketplaces">Asks that must remain for a price to exist; at least 1.</param>
/// <param name="PriceDecimals">Decimals of the price: cents, or more for a game's own currency, in which some items cost less than a hundredth.</param>
/// <param name="CheapestOfferLeads">
/// True where everyone can buy every offer: then nothing costs more than its cheapest offer, however many sellers ask more, and only asks up to
/// <paramref name="OutlierFactor"/> times that offer count. False for the exchanges of a game, whose markets are closed to each other.
/// </param>
public sealed record ReferencePriceRule(TimeSpan MaximumAge, decimal OutlierFactor, decimal TwoAskFactor, int MinimumMarketplaces, int PriceDecimals = 2, bool CheapestOfferLeads = false);
