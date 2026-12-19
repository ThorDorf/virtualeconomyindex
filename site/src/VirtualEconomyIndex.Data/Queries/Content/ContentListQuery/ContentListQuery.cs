using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>
/// Reads one page of the editorial pages of one content type in at most 2 statements: the count and the page with its game slug.
/// Drafts are excluded. <c>GlossaryTerm</c> is ordered by title; every other type by publication date, newest first, then title.
/// </summary>
internal sealed class ContentListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IContentListQuery
{
    public async Task<ContentListReadModel> GetAsync(ContentType contentType, PagedRequest page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);

        var result = await cachedQuery.GetOrCreateAsync<ContentListReadModel>(
            $"ContentList:{contentType}:{page.PageNumber}:{page.PageSize}",
            QueryCachePolicyNames.Editorial,
            [CacheTags.Content],
            token => ReadAsync(contentType, page, token),
            cancellationToken);

        return result ?? throw new InvalidOperationException("The content list query never returns null.");
    }

    private async Task<ContentListReadModel?> ReadAsync(ContentType contentType, PagedRequest page, CancellationToken cancellationToken)
    {
        var publishedPages = from contentPage in context.Set<ContentPage>().AsNoTracking()
                             join game in context.Set<Game>().AsNoTracking() on contentPage.GameIdentifier equals game.Identifier into games
                             from game in games.DefaultIfEmpty()
                             where contentPage.ContentType == contentType && !contentPage.IsDraft
                             select new { contentPage, game };

        var totalCount = await publishedPages.CountAsync(cancellationToken);

        var ordered = contentType == ContentType.GlossaryTerm
            ? publishedPages.OrderBy(entry => entry.contentPage.Title).ThenBy(entry => entry.contentPage.Identifier)
            : publishedPages
                .OrderByDescending(entry => entry.contentPage.PublishedOn)
                .ThenBy(entry => entry.contentPage.Title)
                .ThenBy(entry => entry.contentPage.Identifier);

        var rows = totalCount == 0 || page.Offset >= totalCount
            ? []
            : await ordered
                .Skip(page.Offset)
                .Take(page.PageSize)
                .Select(entry => new ContentListRow
                {
                    Title = entry.contentPage.Title,
                    Description = entry.contentPage.Description,
                    UrlPath = entry.contentPage.UrlPath,
                    AuthorSlug = entry.contentPage.AuthorSlug,
                    GameSlug = entry.game == null ? null : entry.game.Slug,
                    PublishedOnYear = entry.contentPage.PublishedOn.HasValue ? entry.contentPage.PublishedOn.Value.Year : null,
                    PublishedOnMonth = entry.contentPage.PublishedOn.HasValue ? entry.contentPage.PublishedOn.Value.Month : null,
                    PublishedOnDay = entry.contentPage.PublishedOn.HasValue ? entry.contentPage.PublishedOn.Value.Day : null,
                    UpdatedOnYear = entry.contentPage.UpdatedOn.Year,
                    UpdatedOnMonth = entry.contentPage.UpdatedOn.Month,
                    UpdatedOnDay = entry.contentPage.UpdatedOn.Day,
                })
                .ToListAsync(cancellationToken);

        return new ContentListReadModel(
            contentType,
            rows.Select(row => row.ToEntry()).ToList(),
            totalCount);
    }
}
