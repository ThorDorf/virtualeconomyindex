using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Ingestion.History.SteamListingHistory;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>Registers the pages of the Steam trading cards, their prices and the job that reads them.</summary>
public sealed class SteamTradingCardsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<SteamTradingCardOptions>()
            .Bind(configuration.GetSection(SteamTradingCardOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.Sales.TrueForAll(IsValid), "A sale of SteamTradingCards:Sales has no card, a value outside its range, or days in the wrong order.")
            .ValidateOnStart();
        services.AddExchangeRatesQuery(configuration);
        services.TryAddSingleton<SteamTradingCardPriceStore>();
        services.AddBackgroundJob<SteamTradingCardPriceJob>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, SteamTradingCardsNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, SteamTradingCardsSitemapPathSource>());
    }

    private static bool IsValid(SteamSaleOptions sale) =>
        sale.StartsOn < sale.EndsOn
        && sale.EndsOn <= sale.CardsExpireOn
        && IsValidObject(sale)
        && sale.Cards.TrueForAll(IsValidObject);

    private static bool IsValidObject(object value) => Validator.TryValidateObject(value, new ValidationContext(value), null, validateAllProperties: true);
}
