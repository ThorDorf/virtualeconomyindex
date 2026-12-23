using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Pricing.PriceConfirmation;
using VirtualEconomyIndex.Web.Components.Navigation;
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
        services.Configure<RazorPagesOptions>(options => options.Conventions.AddPageRouteModelConvention("/TradingCardLists/List/TradingCardList", AddGainersAddress));
        services.AddPriceConfirmation(configuration);
        services.TryAddScoped<TradingCardListReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, TradingCardListsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, TradingCardListSitemapPathSource>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, TradingCardListNavigationEntryProvider>());
    }

    /// <summary>The gainers of a card game are one of its lists. The order puts this page before the gainers page of the other games.</summary>
    private static void AddGainersAddress(PageRouteModel page) => page.Selectors.Add(new SelectorModel
    {
        AttributeRouteModel = new AttributeRouteModel { Template = $"{{gameSlug:game:{TradingCardListRouteConstraint.Name}}}/movers/gainers/", Order = -1 },
    });
}
