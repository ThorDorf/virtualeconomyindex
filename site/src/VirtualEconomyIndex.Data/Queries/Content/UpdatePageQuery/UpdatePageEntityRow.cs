#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>One row of the combined entity statement; the prices are turned into read models afterwards.</summary>
internal sealed class UpdatePageEntityRow
{
    public GameUpdateEntityType EntityType { get; init; }

    public int EntityIdentifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public decimal? FirstObservedPrice { get; init; }

    public DateTime? FirstObservedAtUtc { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? ReferenceCalculatedAtUtc { get; init; }

    /// <summary>The path of the page, or null when it is not served.</summary>
    public string? UrlPath { get; init; }
}
