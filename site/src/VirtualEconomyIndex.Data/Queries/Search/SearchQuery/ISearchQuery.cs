using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>Ranked site search over <c>search_documents</c>: exact title, start of the title, whole words, parts of words, then popularity (data model section 7).</summary>
public interface ISearchQuery
{
    /// <summary>
    /// Searches for <paramref name="text"/> (trimmed). Text under 2 or over 80 characters, or an unknown game, gives an empty
    /// result without a statement or with one statement respectively. <paramref name="limit"/> is from 1 to 50.
    /// </summary>
    Task<SearchReadModel> GetAsync(
        string text,
        string? gameSlug,
        SearchDocumentType? documentType,
        int limit,
        CancellationToken cancellationToken);
}
