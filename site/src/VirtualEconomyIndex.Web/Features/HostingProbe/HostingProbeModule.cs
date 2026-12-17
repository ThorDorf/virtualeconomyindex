using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.HostingProbe;

/// <summary>Registers the hosting probe and maps <c>GET /owner/hosting-probe?key=&lt;Owner:Key&gt;</c>.</summary>
public sealed class HostingProbeModule : IFeatureModule, IEndpointModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHostingProbe(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHostingProbe();
    }
}
