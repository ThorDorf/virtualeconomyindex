using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>Registers the sentence families of the item and variant data summary.</summary>
public sealed class DescriptiveTextItemModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDescriptiveTextItem(configuration);
    }
}
