using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

/// <summary>Answers every search with the documents it was given, ignoring the limit as a lenient fake would, and records the calls.</summary>
internal sealed class FakeSearchQuery(IReadOnlyList<SearchResultReadModel> documents) : ISearchQuery
{
    public List<(string Text, string? GameSlug, SearchDocumentType? DocumentType, int Limit)> Calls { get; } = [];

    public Task<SearchReadModel> GetAsync(string text, string? gameSlug, SearchDocumentType? documentType, int limit, CancellationToken cancellationToken)
    {
        Calls.Add((text, gameSlug, documentType, limit));
        return Task.FromResult(new SearchReadModel(text, documents));
    }

    public static SearchResultReadModel Document(SearchDocumentType type, string title, string urlPath) =>
        new(type, 1, title, urlPath, null, "cs2", true, null, null);
}
