using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>The metadata of one editorial page. The body is not here: it stays in the Markdown file named by <see cref="SourcePath"/>.</summary>
public sealed record ContentPageReadModel(
    int Identifier,
    ContentType ContentType,
    string SourcePath,
    string UrlPath,
    string Title,
    string Description,
    string? AuthorSlug,
    string? GameSlug,
    string? RelatedEntityType,
    int? RelatedEntityIdentifier,
    DateOnly? PublishedOn,
    DateOnly UpdatedOn,
    string ContentHash);
