using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.MandarinPeel;

/// <summary>Registers the mandarin peel game: its texts and its two addresses in the sitemap.</summary>
public sealed class MandarinPeelModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, MandarinPeelSitemapPathSource>());
    }
}
