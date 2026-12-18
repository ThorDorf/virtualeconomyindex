namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>An index to build: its constituents (equal weights) and, optionally, the values its latest figures are pinned to.</summary>
internal sealed record SampleIndexPlan(
    short IndexIdentifier,
    DateOnly BaseDate,
    decimal BaseValue,
    IReadOnlyList<SampleVariantMarket> Constituents,
    decimal? PinnedCurrentValue,
    decimal? PinnedPreviousCloseValue);
