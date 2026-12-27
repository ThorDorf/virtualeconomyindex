using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>Registers the loadouts by colour and budget: their options, the reader and the entries that lead to them.</summary>
public sealed class LoadoutModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<LoadoutOptions>()
            .Bind(configuration.GetSection(LoadoutOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.Colours.Contains(options.DefaultColour) && options.Budgets.Contains(options.DefaultBudget) && options.ListedBudgets.All(options.Budgets.Contains),
                "Loadout:DefaultColour must be one of Colours, DefaultBudget and ListedBudgets must be among Budgets.")
            .ValidateOnStart();
        services.AddGameListQuery(configuration);
        services.AddLoadoutQuery(configuration);
        services.TryAddScoped<LoadoutReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, LoadoutSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, LoadoutNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, LoadoutSitemapPathSource>());
    }
}
