using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PokemonCardDetails;

/// <summary>Registers the card details section of the item page of Pokémon cards (task EXP-039).</summary>
public sealed class PokemonCardDetailsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, PokemonCardDetailsSection>());
}
