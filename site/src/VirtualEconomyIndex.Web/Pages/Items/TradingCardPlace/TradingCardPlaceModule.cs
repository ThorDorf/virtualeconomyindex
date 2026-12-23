using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardPlace;

/// <summary>Registers the section with the place of a card in its set.</summary>
public sealed class TradingCardPlaceModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, TradingCardPlaceSection>());
}
