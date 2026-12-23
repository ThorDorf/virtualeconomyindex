namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>The game to import, with the key its sources know it by (730 for Counter-Strike 2).</summary>
public sealed record ImportGame(short Identifier, string Slug, string SourceGameKey);

/// <summary>
/// One variant that has a market hash name. <paramref name="TradedValue"/> is its sales of the last 30 days times their average
/// price; <paramref name="PricedMarketplaceCount"/> the displayed marketplaces that list it with a price.
/// </summary>
public sealed record ImportVariant(
    int VariantIdentifier,
    int ItemIdentifier,
    string MarketHashName,
    bool IsDefaultVariant,
    int? ContainerIdentifier,
    decimal ListedValue,
    bool IsIndexConstituent = false,
    int PricedMarketplaceCount = 0,
    decimal TradedValue = 0m)
{
    /// <summary>The sales of the last 30 days; read only for the games besides the main one, whose order it is.</summary>
    public int SaleCount { get; init; }

    /// <summary>One of the items with the most money listed, which fill the market map of the game; read only for the games besides the main one.</summary>
    public bool IsMostListed { get; init; }
}

/// <summary>One price page of the open cohort (<paramref name="IsInOpenCohort"/>) or of the next one.</summary>
public sealed record CohortPage(string PageType, int EntityIdentifier, int ReleasePriority, bool IsInOpenCohort);

/// <summary>The pages that come first, and a key that changes when a cohort opens or closes.</summary>
public sealed record CohortPages(string CohortKey, IReadOnlyList<CohortPage> Pages);
