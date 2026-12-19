using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>Registers the cohort administration command (<c>--seo-cohorts</c>).</summary>
public sealed class CohortsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoCohorts(configuration);
    }
}
