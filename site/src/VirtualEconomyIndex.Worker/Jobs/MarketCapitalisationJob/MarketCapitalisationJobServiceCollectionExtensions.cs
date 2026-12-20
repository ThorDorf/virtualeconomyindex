using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

public static class MarketCapitalisationJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="MarketCapitalisationJob"/>, its store and, for the daily close, the
    /// <see cref="DailyRollupRecomputer"/> with the writers it calls (registered without the daily rollup job itself), and binds
    /// <c>MarketCapitalisation</c>. The schedule is <c>Jobs:MarketCapitalisationJob</c>.
    /// </summary>
    public static IServiceCollection AddMarketCapitalisationJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<MarketCapitalisationJobOptions>()
            .Bind(configuration.GetSection(MarketCapitalisationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddDailyRollupWriter();
        services.TryAddScoped<IReferencePriceDailyWriter, ReferencePriceDailyWriter>();
        services.TryAddScoped<DailyRollupRecomputer>();
        services.TryAddScoped<IMarketCapitalisationStore, MarketCapitalisationStore>();
        services.AddBackgroundJob<MarketCapitalisationJob>();
        return services;
    }
}
