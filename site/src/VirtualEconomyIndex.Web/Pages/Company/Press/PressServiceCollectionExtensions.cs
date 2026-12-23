using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Company.Press;

public static class PressServiceCollectionExtensions
{
    public static IServiceCollection AddCompanyPress(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<INavigationEntryProvider, PressNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, PressSitemapPathSource>();
        return services;
    }
}
