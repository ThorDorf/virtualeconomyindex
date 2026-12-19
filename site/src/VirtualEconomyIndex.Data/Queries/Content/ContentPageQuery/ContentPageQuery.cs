using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

internal sealed class ContentPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IContentPageQuery
{
    public Task<ContentPageReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlPath);

        return cachedQuery.GetOrCreateAsync(
            $"ContentPage:{urlPath}",
            QueryCachePolicyNames.Editorial,
            [CacheTags.Content],
            token => ReadAsync(urlPath, token),
            cancellationToken);
    }

    private async Task<ContentPageReadModel?> ReadAsync(string urlPath, CancellationToken cancellationToken)
    {
        // One statement: the unique index uq_content_pages_url_path, and a left join to games for the game slug.
        var row = await (from page in context.Set<ContentPage>().AsNoTracking()
                         join game in context.Set<Game>().AsNoTracking() on page.GameIdentifier equals game.Identifier into games
                         from game in games.DefaultIfEmpty()
                         where page.UrlPath == urlPath && !page.IsDraft
                         select new ContentPageRow
                         {
                             Identifier = page.Identifier,
                             ContentType = page.ContentType,
                             SourcePath = page.SourcePath,
                             UrlPath = page.UrlPath,
                             Title = page.Title,
                             Description = page.Description,
                             AuthorSlug = page.AuthorSlug,
                             GameSlug = game == null ? null : game.Slug,
                             RelatedEntityType = page.RelatedEntityType,
                             RelatedEntityIdentifier = page.RelatedEntityIdentifier,
                             PublishedOnYear = page.PublishedOn.HasValue ? page.PublishedOn.Value.Year : null,
                             PublishedOnMonth = page.PublishedOn.HasValue ? page.PublishedOn.Value.Month : null,
                             PublishedOnDay = page.PublishedOn.HasValue ? page.PublishedOn.Value.Day : null,
                             UpdatedOnYear = page.UpdatedOn.Year,
                             UpdatedOnMonth = page.UpdatedOn.Month,
                             UpdatedOnDay = page.UpdatedOn.Day,
                             ContentHash = page.ContentHash,
                         })
            .FirstOrDefaultAsync(cancellationToken);

        return row?.ToReadModel();
    }
}
