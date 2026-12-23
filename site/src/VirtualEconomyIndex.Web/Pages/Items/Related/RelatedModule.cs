using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>Registers the related items, data summary and methodology links sections (task WEB-023).</summary>
public sealed class RelatedModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemsRelated(configuration);
    }
}
