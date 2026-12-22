using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Registers the price lists of the games; found by assembly scanning.</summary>
public sealed class ItemPriceListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemPriceLists(configuration);
    }
}
