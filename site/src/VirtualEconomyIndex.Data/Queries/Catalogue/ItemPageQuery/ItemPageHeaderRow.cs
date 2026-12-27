using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The item, its game, class, rarity, category and page state, read in one statement.</summary>
internal sealed class ItemPageHeaderRow
{
    public short GameIdentifier { get; init; }

    public string GameSlug { get; init; } = string.Empty;

    public string GameName { get; init; } = string.Empty;

    public string GameShortName { get; init; } = string.Empty;

    public string? NativeCurrencyCode { get; init; }

    public int ItemIdentifier { get; init; }

    public string SourceKey { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? ImageSourceUrl { get; init; }

    public string? ImageFileName { get; init; }

    /// <summary>The year, month and day of <c>released_on</c>, read as numbers: the provider cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.</summary>
    public int? ReleasedOnYear { get; init; }

    public int? ReleasedOnMonth { get; init; }

    public int? ReleasedOnDay { get; init; }

    public DateOnly? ReleasedOn =>
        this is { ReleasedOnYear: { } year, ReleasedOnMonth: { } month, ReleasedOnDay: { } day } ? new DateOnly(year, month, day) : null;

    public ItemStatus Status { get; init; }

    public int? DefaultVariantIdentifier { get; init; }

    public string? AttributesJson { get; init; }

    public short ItemClassIdentifier { get; init; }

    public string ClassKey { get; init; } = string.Empty;

    public ItemClassTemplate TemplateName { get; init; }

    public string? RarityName { get; init; }

    public string? RarityColourHex { get; init; }

    public int? CategoryIdentifier { get; init; }

    public string? CategoryName { get; init; }

    public string? CategoryPath { get; init; }

    public string? ParentCategoryName { get; init; }

    public string? ParentCategoryPath { get; init; }

    public IndexState? IndexState { get; init; }
}
