using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One variant that can be put into a contract. <see cref="Reference"/> is the text it was asked for with.</summary>
public sealed record TradeUpContractInputReadModel(
    string Reference,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    int CollectionIdentifier,
    string CollectionName,
    string RarityName,
    int RarityRank,
    bool IsStatTrak,
    bool IsSouvenir,
    Exterior Exterior,
    decimal MinimumFloat,
    decimal MaximumFloat,
    PriceReadModel? ReferencePrice)
{
    /// <summary>The name on the Steam market, such as "AK-47 | Redline (Field-Tested)".</summary>
    public string? MarketHashName { get; init; }

    public string? ImageSourceUrl { get; init; }

    /// <summary>The identifier of the variant, to find its offers.</summary>
    public int VariantIdentifier { get; init; }

    /// <summary>What <see cref="ReferencePrice"/> rests on; null without a price.</summary>
    public TradeUpPriceEvidence? Evidence { get; init; }
}
