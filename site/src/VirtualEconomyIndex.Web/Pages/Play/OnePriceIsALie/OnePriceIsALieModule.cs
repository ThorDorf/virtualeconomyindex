using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>Registers the game "One price is a lie": its options, rounds, footer entry and sitemap entry.</summary>
public sealed class OnePriceIsALieModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<OnePriceIsALieOptions>()
            .Bind(configuration.GetSection(OnePriceIsALieOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.Games.Count > 0 && options.Games.Values.All(IsValid), "OnePriceIsALie:Games is empty or has a value outside its range.")
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.AddSingleton(new DailyGame(OnePriceIsALieModel.DailyGameKey, OnePriceIsALieModel.PagePath, "One price is a lie", 3));
        services.TryAddScoped<KnownItemPrices>();
        services.TryAddScoped<OnePriceIsALieRounds>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, OnePriceIsALieNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, OnePriceIsALieSitemapPathSource>());
    }

    private static bool IsValid(OnePriceIsALieGameOptions game) =>
        Validator.TryValidateObject(game, new ValidationContext(game), null, validateAllProperties: true);
}
