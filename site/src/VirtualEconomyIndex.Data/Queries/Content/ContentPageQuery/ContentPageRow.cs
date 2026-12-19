using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>
/// The page as the statement returns it. The provider cannot read a <c>DATE</c> column into <c>DateOnly</c> in a projection,
/// so the dates arrive as year, month and day (the convention of ItemPageHeaderRow).
/// </summary>
internal sealed class ContentPageRow
{
    public int Identifier { get; init; }

    public ContentType ContentType { get; init; }

    public string SourcePath { get; init; } = string.Empty;

    public string UrlPath { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string? AuthorSlug { get; init; }

    public string? GameSlug { get; init; }

    public string? RelatedEntityType { get; init; }

    public int? RelatedEntityIdentifier { get; init; }

    public int? PublishedOnYear { get; init; }

    public int? PublishedOnMonth { get; init; }

    public int? PublishedOnDay { get; init; }

    public int UpdatedOnYear { get; init; }

    public int UpdatedOnMonth { get; init; }

    public int UpdatedOnDay { get; init; }

    public string ContentHash { get; init; } = string.Empty;

    public ContentPageReadModel ToReadModel() =>
        new(
            Identifier,
            ContentType,
            SourcePath,
            UrlPath,
            Title,
            Description,
            AuthorSlug,
            GameSlug,
            RelatedEntityType,
            RelatedEntityIdentifier,
            PublishedOnYear is { } year && PublishedOnMonth is { } month && PublishedOnDay is { } day
                ? new DateOnly(year, month, day)
                : null,
            new DateOnly(UpdatedOnYear, UpdatedOnMonth, UpdatedOnDay),
            ContentHash);
}
