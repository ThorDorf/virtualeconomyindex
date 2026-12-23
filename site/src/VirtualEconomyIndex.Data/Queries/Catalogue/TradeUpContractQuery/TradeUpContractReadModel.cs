namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// <see cref="Inputs"/> holds one entry per distinct reference that names a skin with an exterior, a float range, a rarity
/// and a collection. A name without its exterior, such as "AK-47 | Redline", gives one entry per exterior, all with that
/// reference. <see cref="Candidates"/> holds each collection and item once.
/// </summary>
public sealed record TradeUpContractReadModel(
    IReadOnlyList<TradeUpContractInputReadModel> Inputs,
    IReadOnlyList<TradeUpContractCandidateReadModel> Candidates)
{
    /// <summary>The references that name an item of the catalogue which cannot go into a contract, such as a case. Any other reference without an input is unknown.</summary>
    public IReadOnlyList<string> UnusableReferences { get; init; } = [];
}
