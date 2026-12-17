using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>Registers the security headers of every response (architecture section 3.8).</summary>
public sealed class SecurityHeadersModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSecurityHeaders(configuration);
    }
}
