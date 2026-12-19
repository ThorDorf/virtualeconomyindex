using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>Registers the indexation report import command (<c>--seo-indexation-import</c>).</summary>
public sealed class IndexationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoIndexation(configuration);
    }
}
