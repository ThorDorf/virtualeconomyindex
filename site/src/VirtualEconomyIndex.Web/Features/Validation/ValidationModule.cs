using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Features.Validation;

/// <summary>Registers the validation workstream: the experiment registry and the first-party event counter (VAL-004).</summary>
public sealed class ValidationModule : IFeatureModule, IEndpointModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddValidation(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapValidationEvents();
    }
}
