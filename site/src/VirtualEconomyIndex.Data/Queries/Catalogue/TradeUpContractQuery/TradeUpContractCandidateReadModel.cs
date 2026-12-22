namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item one rarity above an input, in the collection of that input, with its normal and StatTrak variants.</summary>
public sealed record TradeUpContractCandidateReadModel(
    int CollectionIdentifier,
    string CollectionName,
    string ItemName,
    string ItemSlug,
    decimal MinimumFloat,
    decimal MaximumFloat,
    IReadOnlyList<TradeUpContractVariantReadModel> Variants)
{
    public string? ImageSourceUrl { get; init; }
}
