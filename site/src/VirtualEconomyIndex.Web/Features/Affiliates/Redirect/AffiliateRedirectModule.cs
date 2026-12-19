using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>Registers the outbound redirect's services; the endpoint is found as an <see cref="IEndpointModule"/>.</summary>
public sealed class AffiliateRedirectModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAffiliateRedirect(configuration);
    }
}
