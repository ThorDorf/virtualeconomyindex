using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.Advertising.AdSense;

public sealed class AdSenseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<ISeoHeadContributor, AdSenseOwnershipHeadContributor>();
    }
}
