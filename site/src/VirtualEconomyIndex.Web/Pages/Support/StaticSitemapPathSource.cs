using System.Runtime.CompilerServices;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>
/// The base of the sitemap source of a hub or hand-written page (convention W13): a subclass in the page's folder supplies
/// its paths with their last change, and the page's module registers it as a scoped <see cref="IStaticSitemapPathSource"/>.
/// </summary>
public abstract class StaticSitemapPathSource : IStaticSitemapPathSource
{
    public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var paths = await GetPathsAsync(cancellationToken);
        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return path;
        }
    }

    /// <summary>The site-relative paths (leading and trailing slash) with their last change in Coordinated Universal Time.</summary>
    protected abstract ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken);
}
