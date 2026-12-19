namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>One published content page in a list: its stored metadata, without the body.</summary>
public sealed record ContentSummary(
    string Title,
    string Description,
    string UrlPath,
    string? AuthorSlug,
    string? GameSlug,
    DateOnly? PublishedOn,
    DateOnly UpdatedOn);
