using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>A step from one rarity tier to the tier above it: the cheapest priced input and the priced outcomes.</summary>
public sealed record TradeUpPath(
    string InputRarityName,
    string OutcomeRarityName,
    CollectionPageItemReadModel Input,
    IReadOnlyList<CollectionPageItemReadModel> Outcomes);
