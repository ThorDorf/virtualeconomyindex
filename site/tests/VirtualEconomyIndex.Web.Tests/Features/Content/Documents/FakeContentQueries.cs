using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

/// <summary>A content page query that answers from a dictionary of rows keyed by URL path.</summary>
internal sealed class FakeContentPageQuery : IContentPageQuery
{
    public Dictionary<string, ContentPageReadModel> Rows { get; } = new(StringComparer.Ordinal);

    public Task<ContentPageReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.GetValueOrDefault(urlPath));

    public void Add(string urlPath, string sourcePath, string contentHash = "hash-1", string? gameSlug = null) =>
        Rows[urlPath] = new ContentPageReadModel(
            1,
            ContentType.Article,
            sourcePath,
            urlPath,
            "Stored title",
            "Stored description",
            "thor",
            gameSlug,
            null,
            null,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 3, 4),
            contentHash);
}

/// <summary>A content list query that returns fixed entries and records the requests it received.</summary>
internal sealed class FakeContentListQuery : IContentListQuery
{
    public List<ContentListEntryReadModel> Entries { get; } = [];

    public List<(ContentType ContentType, PagedRequest Page)> Requests { get; } = [];

    public Task<ContentListReadModel> GetAsync(ContentType contentType, PagedRequest page, CancellationToken cancellationToken)
    {
        Requests.Add((contentType, page));
        return Task.FromResult(new ContentListReadModel(contentType, Entries, Entries.Count));
    }
}
