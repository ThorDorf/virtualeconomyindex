using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;

/// <summary>Registers the card sections of the item page of Pokémon and Yu-Gi-Oh! cards (tasks EXP-039 and EXP-052).</summary>
public sealed class TradingCardDetailsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, TradingCardDetailsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, TradingCardEditionsSection>());
    }
}
