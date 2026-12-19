using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The collection, its game and its page state, read in one statement.</summary>
internal sealed class CollectionPageHeaderRow
{
    public short GameIdentifier { get; init; }

    public string GameSlug { get; init; } = string.Empty;

    public string GameName { get; init; } = string.Empty;

    public string GameShortName { get; init; } = string.Empty;

    public int Identifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    /// <summary>The year, month and day of <c>released_on</c>, read as numbers: the provider cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.</summary>
    public int? ReleasedOnYear { get; init; }

    public int? ReleasedOnMonth { get; init; }

    public int? ReleasedOnDay { get; init; }

    public DateOnly? ReleasedOn =>
        this is { ReleasedOnYear: { } year, ReleasedOnMonth: { } month, ReleasedOnDay: { } day } ? new DateOnly(year, month, day) : null;

    public IndexState? IndexState { get; init; }
}
