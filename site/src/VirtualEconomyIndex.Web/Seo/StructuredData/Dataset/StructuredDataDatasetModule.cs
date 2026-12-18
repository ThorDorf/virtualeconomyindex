using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

/// <summary>Registers the <c>Dataset</c> node builder for index and statistics pages.</summary>
public sealed class StructuredDataDatasetModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataDataset(configuration);
    }
}
