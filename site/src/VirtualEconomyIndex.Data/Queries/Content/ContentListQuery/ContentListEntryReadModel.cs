#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>The metadata of one editorial page in a list. The body stays in the Markdown file, which is not read here.</summary>
public sealed record ContentListEntryReadModel(
    string Title,
    string Description,
    string UrlPath,
    string? AuthorSlug,
    string? GameSlug,
    DateOnly? PublishedOn,
    DateOnly UpdatedOn);
