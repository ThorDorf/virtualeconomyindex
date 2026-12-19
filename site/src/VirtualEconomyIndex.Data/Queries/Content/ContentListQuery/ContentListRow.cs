#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>
/// A list entry as the statement returns it. The provider cannot read a <c>DATE</c> column into <c>DateOnly</c> in a projection,
/// so the dates arrive as year, month and day (the convention of <see cref="ContentPageRow"/>).
/// </summary>
internal sealed class ContentListRow
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string UrlPath { get; init; } = string.Empty;

    public string? AuthorSlug { get; init; }

    public string? GameSlug { get; init; }

    public int? PublishedOnYear { get; init; }

    public int? PublishedOnMonth { get; init; }

    public int? PublishedOnDay { get; init; }

    public int UpdatedOnYear { get; init; }

    public int UpdatedOnMonth { get; init; }

    public int UpdatedOnDay { get; init; }

    public ContentListEntryReadModel ToEntry() =>
        new(
            Title,
            Description,
            UrlPath,
            AuthorSlug,
            GameSlug,
            PublishedOnYear is { } year && PublishedOnMonth is { } month && PublishedOnDay is { } day
                ? new DateOnly(year, month, day)
                : null,
            new DateOnly(UpdatedOnYear, UpdatedOnMonth, UpdatedOnDay));
}
