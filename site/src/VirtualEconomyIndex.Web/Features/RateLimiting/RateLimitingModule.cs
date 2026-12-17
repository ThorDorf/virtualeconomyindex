using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>Registers the site's rate limiters (architecture section 3.8); the host's <c>UseRateLimiter</c> applies them.</summary>
public sealed class RateLimitingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSiteRateLimiting(configuration);
    }
}
