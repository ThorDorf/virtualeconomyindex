namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The current lowest ask of one marketplace for one variant, as input to the reference price.</summary>
public sealed record MarketplaceAsk(
    short MarketplaceIdentifier,
    decimal LowestPrice,
    int Quantity,
    DateTime LastSeenAtUtc,
    bool IncludesInReferencePrice);
