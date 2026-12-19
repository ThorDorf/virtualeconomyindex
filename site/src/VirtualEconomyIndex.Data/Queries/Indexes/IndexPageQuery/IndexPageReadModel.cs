#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The index page (data model section 7, row <c>IndexPage</c>).</summary>
/// <param name="Index">The index.</param>
/// <param name="IndexState">The state of its <c>Index</c> page; <c>Hidden</c> when it has no <c>page_index_states</c> row.</param>
/// <param name="Constituents">The current constituents ordered by position.</param>
/// <param name="Statistics">Changes, all-time high and low, counts and the last rebalance.</param>
/// <param name="LastFinalClose">The newest final daily value; <c>null</c> when the index has none.</param>
/// <param name="MethodologyPath">URL path of the non-draft <c>Methodology</c> content page of this index; <c>null</c> when none exists.</param>
/// <param name="OtherIndexes">The other live indexes ordered by name.</param>
public sealed record IndexPageReadModel(
    IndexPageIndexReadModel Index,
    IndexState IndexState,
    IReadOnlyList<IndexPageConstituentReadModel> Constituents,
    IndexPageStatisticsReadModel Statistics,
    IndexPageCloseReadModel? LastFinalClose,
    string? MethodologyPath,
    IReadOnlyList<IndexPageOtherIndexReadModel> OtherIndexes);
