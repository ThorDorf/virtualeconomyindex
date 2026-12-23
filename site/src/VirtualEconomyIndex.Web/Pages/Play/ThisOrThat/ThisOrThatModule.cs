using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;

/// <summary>Registers the game "This or that": its options, rounds, footer entry and sitemap entry.</summary>
public sealed class ThisOrThatModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<ThisOrThatOptions>()
            .Bind(configuration.GetSection(ThisOrThatOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.Games.Count > 0 && options.Games.Values.All(IsValid), "ThisOrThat:Games is empty or has a value outside its range.")
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.AddSingleton(new DailyGame(ThisOrThatModel.DailyGameKey, ThisOrThatModel.PagePath, "This or that", 2));
        services.TryAddScoped<ThisOrThatRounds>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, ThisOrThatNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, ThisOrThatSitemapPathSource>());
    }

    private static bool IsValid(ThisOrThatGameOptions game) =>
        Validator.TryValidateObject(game, new ValidationContext(game), null, validateAllProperties: true);
}
