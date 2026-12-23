using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

public static class ArticlesServiceCollectionExtensions
{
    /// <summary>Registers the learn pages' navigation and sitemap entry.</summary>
    public static IServiceCollection AddLearnArticles(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, LearnNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, LearnSitemapPathSource>());
        return services;
    }
}
