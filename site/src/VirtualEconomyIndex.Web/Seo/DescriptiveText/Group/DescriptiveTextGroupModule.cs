using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>Registers the sentence families of the group data summary.</summary>
public sealed class DescriptiveTextGroupModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDescriptiveTextGroup(configuration);
    }
}
