using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Items.Variant;

/// <summary>Registers the variant page and its two sections (task WEB-024).</summary>
public sealed class VariantModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemsVariant(configuration);
    }
}
