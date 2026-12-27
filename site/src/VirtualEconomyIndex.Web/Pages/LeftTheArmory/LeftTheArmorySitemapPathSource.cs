using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>Adds the page to the static sitemap.</summary>
public sealed class LeftTheArmorySitemapPathSource(ArmoryDepartureList list) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>([new SitemapUrl(LeftTheArmoryModel.Path, LeftTheArmoryModel.CountedAt(list))]);
}
