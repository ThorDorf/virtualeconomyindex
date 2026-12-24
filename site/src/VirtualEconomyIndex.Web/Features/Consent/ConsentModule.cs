using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Consent;

/// <summary>Registers the cookie choice and Google Analytics, which waits for it (decisions HOST-7 and MON-6).</summary>
public sealed class ConsentModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddConsent(configuration);
    }
}
