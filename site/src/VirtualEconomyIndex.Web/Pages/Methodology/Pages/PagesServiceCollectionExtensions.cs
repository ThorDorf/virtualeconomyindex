using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

public static class PagesServiceCollectionExtensions
{
    public static IServiceCollection AddMethodologyPages(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, MethodologyNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, MethodologySitemapPathSource>());
        return services;
    }
}
