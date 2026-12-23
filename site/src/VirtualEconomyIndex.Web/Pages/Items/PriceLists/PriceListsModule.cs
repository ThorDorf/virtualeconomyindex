using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceLists;

/// <summary>Registers the section that leads from an item page and the hub of a game to the price lists of its game (task EXP-010).</summary>
public sealed class PriceListsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, PriceListsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, PriceListsSection>());
    }
}
