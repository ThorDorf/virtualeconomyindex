using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>Registers the index page (task WEB-040).</summary>
public sealed class IndexPageModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexesIndex(configuration);
    }
}
