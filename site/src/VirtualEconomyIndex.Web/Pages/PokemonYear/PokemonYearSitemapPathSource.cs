using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.PokemonYear;

/// <summary>Adds the ranking to the static sitemap.</summary>
public sealed class PokemonYearSitemapPathSource : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>([new SitemapUrl(PokemonYearModel.Path, PokemonYearModel.CountedAtUtc)]);
}
