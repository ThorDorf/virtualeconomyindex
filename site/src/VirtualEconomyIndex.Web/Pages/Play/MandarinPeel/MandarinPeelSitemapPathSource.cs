using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Play.MandarinPeel;

/// <summary>Adds the Japanese and the English page to the static sitemap.</summary>
public sealed class MandarinPeelSitemapPathSource : StaticSitemapPathSource
{
    private static readonly DateTime LastChanged = new(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);

    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(
        [
            new SitemapUrl(MandarinPeelModel.JapanesePath, LastChanged),
            new SitemapUrl(MandarinPeelModel.EnglishPath, LastChanged),
        ]);
}
