using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>Registers the all-items sitemap page of each game (WEB-045).</summary>
public sealed class AllItemsListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAllItemsList(configuration);
    }
}
