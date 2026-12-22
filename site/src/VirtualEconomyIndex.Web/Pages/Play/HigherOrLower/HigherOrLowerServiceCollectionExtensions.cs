using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

public static class HigherOrLowerServiceCollectionExtensions
{
    /// <summary>Registers the game's options, round reader, footer entry and sitemap entry.</summary>
    public static IServiceCollection AddHigherOrLower(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<HigherOrLowerOptions>()
            .Bind(configuration.GetSection(HigherOrLowerOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<HigherOrLowerRoundReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, HigherOrLowerNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, HigherOrLowerSitemapPathSource>());
        return services;
    }
}
