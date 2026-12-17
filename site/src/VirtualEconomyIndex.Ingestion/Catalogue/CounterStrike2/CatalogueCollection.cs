using System.Diagnostics.CodeAnalysis;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>One record of <c>collections.json</c>.</summary>
/// <remarks>
/// ItemSourceKeys: Source keys of the skins that belong to the collection.<br/>
/// ContainerSourceKeys: Source keys of the containers that drop the collection.<br/>
/// </remarks>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "The record name is fixed by task ING-005; it is a single collection of skins, not a collection type.")]
public sealed record CatalogueCollection(
    string SourceKey,
    string Name,
    string? ReleaseDate,
    string? ImageUrl,
    IReadOnlyList<string> ItemSourceKeys,
    IReadOnlyList<string> ContainerSourceKeys);
