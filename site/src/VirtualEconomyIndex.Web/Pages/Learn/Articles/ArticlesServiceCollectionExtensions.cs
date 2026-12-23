using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

public static class ArticlesServiceCollectionExtensions
{
    /// <summary>Registers the learn pages' navigation, sitemap entry and options, which have defaults and need no configuration file.</summary>
    public static IServiceCollection AddLearnArticles(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services
            .AddOptions<LearnOptions>()
            .Bind(configuration.GetSection(LearnOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, LearnNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, LearnSitemapPathSource>());
        return services;
    }
}
