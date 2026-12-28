using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>Registers the page with every game to play. The rounds come from the modules of the games.</summary>
public sealed class PlayOverviewModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.TryAddScoped<PlayTiles>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<HomePageContext>, HomePlaySection>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<INavigationEntryProvider, PlayOverviewNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, PlayOverviewSitemapPathSource>());
    }
}
