#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>
/// One released item, container or collection. A collection has only a name and a slug: its image and price members are null.
/// <paramref name="CurrentReferencePrice"/> is the reference price of the default variant (no marketplace).
/// </summary>
public sealed record UpdatePageEntityReadModel(
    GameUpdateEntityType EntityType,
    int EntityIdentifier,
    string Name,
    string Slug,
    string? ImageFileName,
    string? ImageSourceUrl,
    decimal? FirstObservedPrice,
    DateTime? FirstObservedAtUtc,
    PriceReadModel? CurrentReferencePrice,
    decimal? ChangeSinceFirstObservedPercent)
{    /// <summary>The path of the page, or null when it is not served.</summary>
    public string? UrlPath { get; init; }
}
