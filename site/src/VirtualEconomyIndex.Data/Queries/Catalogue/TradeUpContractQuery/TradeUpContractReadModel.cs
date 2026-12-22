namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// <see cref="Inputs"/> holds one entry per distinct reference that names a skin with an exterior, a float range, a rarity
/// and a collection; other references are left out. <see cref="Candidates"/> holds each collection and item once.
/// </summary>
public sealed record TradeUpContractReadModel(
    IReadOnlyList<TradeUpContractInputReadModel> Inputs,
    IReadOnlyList<TradeUpContractCandidateReadModel> Candidates);
