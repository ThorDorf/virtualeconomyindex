using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// Registers the demand tests (task VAL-005): the slot's options, the sign-up endpoint and the retention rule of
/// <c>validation_sign_ups</c>. The counter it counts with is registered by <see cref="ValidationModule"/>.
/// </summary>
public sealed class DemandTestModule : IFeatureModule, IEndpointModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DemandTestOptions>()
            .Bind(configuration.GetSection("Validation"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ISignUpWriter, SignUpWriter>();
        services.AddScoped<IRetentionRule, ValidationSignUpRetentionRule>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapValidationSignUps();
    }
}
