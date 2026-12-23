using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>Registers the featured-marketplace module.</summary>
public sealed class FeaturedModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddFeaturedMarketplace(configuration);
    }
}
