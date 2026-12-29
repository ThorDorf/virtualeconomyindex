using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>The overview, the page of every game and every limited item somebody offers.</summary>
public sealed class RobloxSitemapPathSource(RobloxPriceStore store) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var limited = store.Items.Where(item => item.Kind == RobloxItemKinds.Limited && item.Price is not null).ToList();
        var games = store.Items.Where(item => item.Kind == RobloxItemKinds.Game);
        var newest = store.Items.Max(item => item.ReadAtUtc);
        return ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(
            [new SitemapUrl(RobloxModel.PagePath, newest), .. games.Select(game => new SitemapUrl(game.Path, newest)), .. limited.Select(item => new SitemapUrl(item.Path, item.ReadAtUtc))]);
    }
}
