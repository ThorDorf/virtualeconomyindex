using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>Registers the documentation of the data interface: the page, its footer link and its sitemap entry.</summary>
public sealed class FreeDataModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.AddScoped<INavigationEntryProvider, FreeDataNavigationEntryProvider>();
        services.AddScoped<IPageSection<HomePageContext>, HomeFreeDataSection>();
        services.AddScoped<IStaticSitemapPathSource, FreeDataSitemapPathSource>();
    }
}
