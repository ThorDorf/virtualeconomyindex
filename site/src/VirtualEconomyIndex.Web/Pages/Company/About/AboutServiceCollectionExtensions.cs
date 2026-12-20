using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

public static class AboutServiceCollectionExtensions
{
    /// <summary>Registers the navigation entries and the sitemap paths of the company pages. The pages need no options.</summary>
    public static IServiceCollection AddCompanyAbout(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<INavigationEntryProvider, CompanyNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, CompanyPagesSitemapPathSource>();
        return services;
    }
}
