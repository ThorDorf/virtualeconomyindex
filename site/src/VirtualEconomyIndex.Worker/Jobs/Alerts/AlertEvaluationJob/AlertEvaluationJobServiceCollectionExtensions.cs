using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

public static class AlertEvaluationJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="AlertEvaluationJob"/>. The host supplies the <c>IPriceTextFormatter</c>.</summary>
    public static IServiceCollection AddAlertEvaluationJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AlertEvaluationJobOptions>()
            .Bind(configuration.GetSection(AlertEvaluationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<AlertMarketReader>();
        services.TryAddScoped<AlertTriggerProcessor>();
        services.AddBackgroundJob<AlertEvaluationJob>();
        return services;
    }
}
