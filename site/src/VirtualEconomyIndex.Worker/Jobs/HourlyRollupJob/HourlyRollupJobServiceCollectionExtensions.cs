using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

public static class HourlyRollupJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="HourlyRollupJob"/>, <see cref="HourlyRollupRecomputer"/> (usable without the job) and the
    /// <see cref="IHourlyRollupWriter"/> they call. The schedule is <c>Jobs:HourlyRollupJob</c>.
    /// </summary>
    public static IServiceCollection AddHourlyRollupJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<HourlyRollupJobOptions>()
            .Bind(configuration.GetSection(HourlyRollupJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<HourlyRollupOptions>()
            .Bind(configuration.GetSection(HourlyRollupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHourlyRollupWriter();
        services.AddScoped<HourlyRollupRecomputer>();
        services.AddBackgroundJob<HourlyRollupJob>();
        return services;
    }
}
