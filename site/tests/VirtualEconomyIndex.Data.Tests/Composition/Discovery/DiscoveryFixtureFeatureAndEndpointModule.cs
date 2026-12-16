using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

/// <summary>Implements both module interfaces, so discovery must create it once and list it in both.</summary>
public sealed class DiscoveryFixtureFeatureAndEndpointModule : IFeatureModule, IEndpointModule
{
    public const string RoutePattern = "/discovery-fixture/";

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton(new DiscoveryFixtureRegistration(GetType()));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(RoutePattern, () => Results.Text("discovery fixture"));
    }
}
