using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>Registers the item page (task WEB-020).</summary>
public sealed class ItemModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemsItem(configuration);
    }
}
