using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>
/// The sitemap entry of the update list of each released game that has a published update (convention W13). When the list cannot
/// be read it is left out and the failure is logged, so the sitemap still lists every other page.
/// </summary>
public sealed partial class UpdatesSitemapPathSource(
    IGameListQuery gameListQuery,
    UpdateTiles updateTiles,
    ILogger<UpdatesSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var paths = new List<SitemapUrl>();
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                var updates = await updateTiles.ReadAsync(game.Slug, cancellationToken);
                // As on the page: a list that shows no tile is not for search engines.
                if ((await updateTiles.BuildAsync(updates, cancellationToken)).Count > 0)
                {
                    paths.Add(new SitemapUrl(UpdatePaths.List(game.Slug), updates.Max(update => update.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));
                }
            }

            return paths;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogListUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The update lists are left out of the sitemap because the updates could not be read.")]
    private partial void LogListUnreadable(Exception exception);
}
