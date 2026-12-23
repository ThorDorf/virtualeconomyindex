using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>Registers the item list pages (task WEB-019).</summary>
public sealed class ListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemListsList(configuration);
    }
}
