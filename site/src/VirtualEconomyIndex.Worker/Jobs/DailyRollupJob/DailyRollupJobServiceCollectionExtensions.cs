using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

public static class DailyRollupJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="DailyRollupJob"/>, <see cref="DailyRollupRecomputer"/> (usable without the job) and the
    /// <see cref="IDailyRollupWriter"/> they call. The schedule is <c>Jobs:DailyRollupJob</c>, its settings are <see cref="DailyRollupOptions"/>.
    /// </summary>
    public static IServiceCollection AddDailyRollupJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DailyRollupOptions>()
            .Bind(configuration.GetSection(DailyRollupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddDailyRollupWriter();
        services.AddScoped<IReferencePriceDailyWriter, ReferencePriceDailyWriter>();
        services.AddScoped<DailyRollupRecomputer>();
        services.AddBackgroundJob<DailyRollupJob>();
        return services;
    }
}
