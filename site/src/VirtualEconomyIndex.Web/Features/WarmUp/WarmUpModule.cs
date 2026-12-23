using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Web.Features.WarmUp;

public sealed class WarmUpModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddWarmUp(configuration);
    }
}

public static class WarmUpServiceCollectionExtensions
{
    public static IServiceCollection AddWarmUp(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<WarmUpOptions>()
            .Bind(configuration.GetSection(WarmUpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<RequestPipeline>();
        services.AddTransient<IStartupFilter, RequestPipelineStartupFilter>();
        services.AddSingleton<IJobStepCompletedHandler, WarmUpHandler>();
        return services;
    }
}
