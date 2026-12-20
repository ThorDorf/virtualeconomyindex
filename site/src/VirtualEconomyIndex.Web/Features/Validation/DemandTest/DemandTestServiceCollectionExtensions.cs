using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

public static class DemandTestServiceCollectionExtensions
{
    public static IServiceCollection AddDemandTest(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DemandTestOptions>()
            .Bind(configuration.GetSection(DemandTestOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<DemandTestContentOptions>()
            .Bind(configuration.GetSection(DemandTestContentOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DemandTestContentOptions>, DemandTestContentOptionsValidator>();

        // The counter's registry, rate limiter and event writer come from ValidationModule (task VAL-004).
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DemandTestText>();
        services.TryAddSingleton<IDemandTestSignUpWriter, DemandTestSignUpWriter>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IRetentionRule, ValidationSignUpRetentionRule>());
        return services;
    }
}
