using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>Registers the demand-test form, its sign-up endpoint and its retention rule (task VAL-005).</summary>
public sealed class DemandTestModule : IFeatureModule, IEndpointModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDemandTest(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDemandTestSignUps();
    }
}
