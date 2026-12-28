using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

public static class HigherOrLowerServiceCollectionExtensions
{
    /// <summary>Registers the game's options, round reader, list of playable games, footer entry and sitemap entry.</summary>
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
            .Validate(options => options.Games.ContainsKey(options.GameSlug), "HigherOrLower:Games must hold the game of HigherOrLower:GameSlug.")
            .Validate(options => options.Games.Values.All(IsValid), "A game of HigherOrLower:Games has a value outside its range.")
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.AddSingleton(new DailyGame(HigherOrLowerModel.DailyGameKey, HigherOrLowerPaths.Default, "Higher or lower", 1));
        services.TryAddScoped<HigherOrLowerRoundReader>();
        services.TryAddScoped<HigherOrLowerGames>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<HomePageContext>, HomeRoundSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, HigherOrLowerNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, HigherOrLowerSitemapPathSource>());
        return services;
    }

    private static bool IsValid(HigherOrLowerGameOptions game) =>
        Validator.TryValidateObject(game, new ValidationContext(game), null, validateAllProperties: true);
}
