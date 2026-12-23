using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

public static class SchedulingServiceCollectionExtensions
{
    /// <summary>
    /// Registers the job runner of architecture section 4.1: <see cref="JobRunnerOptions"/> (validated at start), the
    /// registry, the scheduler, the MySQL lock, recorder and state store, <see cref="JobRunner"/>, the schedule check at
    /// start and the <c>--run-job</c> command. Nothing here is a hosted service (decision TECH-4).
    /// </summary>
    public static IServiceCollection AddScheduling(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<JobRunnerOptions>()
            .Bind(configuration.GetSection(JobRunnerOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.MinimumStepSeconds < options.StepBudgetSeconds,
                "Jobs:MinimumStepSeconds must be below Jobs:StepBudgetSeconds.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<JobRegistry>();
        services.TryAddSingleton<JobScheduler>();
        services.TryAddSingleton<IJobRunLock, MySqlJobRunLock>();
        services.TryAddSingleton<IJobRunRecorder, MySqlJobRunRecorder>();
        services.TryAddSingleton<IJobStateStore, MySqlJobStateStore>();
        services.TryAddSingleton<JobCallActivity>();
        services.TryAddSingleton<JobRunner>();
        services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, JobScheduleValidationStartupFilter>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IHostCommand, RunJobHostCommand>());
        return services;
    }
}
