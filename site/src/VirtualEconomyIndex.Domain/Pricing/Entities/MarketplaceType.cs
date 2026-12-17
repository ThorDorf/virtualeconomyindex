namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The kind of a marketplace or price source (data model section 2.2).</summary>
public enum MarketplaceType
{
    PeerToPeer,
    OperatorStock,
    CommunityMarket,
    InGameExchange,
    PriceAggregator,
}
