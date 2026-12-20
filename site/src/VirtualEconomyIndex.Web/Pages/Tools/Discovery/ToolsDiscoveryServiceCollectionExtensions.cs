using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

public static class ToolsDiscoveryServiceCollectionExtensions
{
    /// <summary>Registers the tools sitemap section and the tools navigation entries.</summary>
    public static IServiceCollection AddToolsDiscovery(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ISitemapSectionProvider, ToolsSitemapSectionProvider>();
        services.AddScoped<INavigationEntryProvider, ToolsNavigationEntryProvider>();
        return services;
    }
}
