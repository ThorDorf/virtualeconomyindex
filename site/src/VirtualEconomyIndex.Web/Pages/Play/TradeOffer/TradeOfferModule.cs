using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

/// <summary>Registers the game "Trade offer": its options, rounds and sitemap entry.</summary>
public sealed class TradeOfferModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<TradeOfferOptions>()
            .Bind(configuration.GetSection(TradeOfferOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.Games.Count > 0 && options.Games.Values.All(IsValid), "TradeOffer:Games is empty or has a value outside its range.")
            .Validate(options => options.FirstValueRatio >= options.LastValueRatio, "TradeOffer:FirstValueRatio is below LastValueRatio.")
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.AddSingleton(new DailyGame(TradeOfferModel.DailyGameKey, TradeOfferModel.PagePath, "Trade offer", 4));
        services.TryAddScoped<KnownItemPrices>();
        services.TryAddScoped<TradeOfferRounds>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, TradeOfferSitemapPathSource>());
    }

    private static bool IsValid(TradeOfferGameOptions game) =>
        Validator.TryValidateObject(game, new ValidationContext(game), null, validateAllProperties: true);
}
