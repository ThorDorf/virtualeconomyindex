using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>Registers the affiliate destination builder.</summary>
public sealed class AffiliateDestinationsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAffiliateDestinations(configuration);
    }
}
