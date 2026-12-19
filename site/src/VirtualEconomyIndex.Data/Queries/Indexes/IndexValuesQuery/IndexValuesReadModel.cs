using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The values of one index at one granularity, ascending by period start.</summary>
public sealed record IndexValuesReadModel(
    short IndexIdentifier,
    IndexValueGranularity Granularity,
    IReadOnlyList<IndexValuePointReadModel> Values);
