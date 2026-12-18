using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>Registers the data summary builder that the sentence families of each page type use.</summary>
public sealed class DescriptiveTextEngineModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDescriptiveTextEngine(configuration);
    }
}
