using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>Registers the lists of cards across all sets, their links on the hub and their place in the sitemap.</summary>
public sealed class TradingCardListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<TradingCardListOptions>()
            .Bind(configuration.GetSection(TradingCardListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.Configure<RouteOptions>(options => options.ConstraintMap[TradingCardListRouteConstraint.Name] = typeof(TradingCardListRouteConstraint));
        services.TryAddScoped<TradingCardListReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, TradingCardListsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, TradingCardListSitemapPathSource>());
    }
}
