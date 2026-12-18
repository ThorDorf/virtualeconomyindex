namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>A released game. The capitalisation is the listed value of the newest snapshot; the change compares it with the newest snapshot at least 24 hours older (both <c>null</c> when none exists).</summary>
public sealed record HomePageGameReadModel(
    short GameIdentifier,
    string Slug,
    string Name,
    int ItemCount,
    decimal? LatestListedCapitalisation,
    decimal? CapitalisationChangePercent24Hours);
