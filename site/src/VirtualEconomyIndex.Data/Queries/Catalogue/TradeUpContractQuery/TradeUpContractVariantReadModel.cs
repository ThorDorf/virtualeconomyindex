using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One exterior of a candidate, or no exterior for a knife without a finish, with its reference price, or <c>null</c> when it has none.</summary>
public sealed record TradeUpContractVariantReadModel(Exterior? Exterior, bool IsStatTrak, PriceReadModel? ReferencePrice)
{
    /// <summary>What <see cref="ReferencePrice"/> rests on; null without a price.</summary>
    public TradeUpPriceEvidence? Evidence { get; init; }
}
