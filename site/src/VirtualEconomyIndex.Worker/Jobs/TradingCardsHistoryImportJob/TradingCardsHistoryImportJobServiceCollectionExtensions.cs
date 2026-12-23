using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsHistoryImportJob;

public static class TradingCardsHistoryImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="TradingCardsHistoryImportJob"/>, its store and its options. The archive client registers itself with the connector.</summary>
    public static IServiceCollection AddTradingCardsHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<TradingCardsHistoryImportJobOptions>()
            .Bind(configuration.GetSection(TradingCardsHistoryImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<TradingCardsHistoryImportStore>();
        services.AddBackgroundJob<TradingCardsHistoryImportJob>();
        return services;
    }
}
