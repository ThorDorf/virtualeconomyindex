using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob;

public static class ExchangeRateHistoryImportJobServiceCollectionExtensions
{
    public static IServiceCollection AddExchangeRateHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ExchangeRateHistoryImportJobOptions>()
            .Bind(configuration.GetSection(ExchangeRateHistoryImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddBackgroundJob<ExchangeRateHistoryImportJob>();
        return services;
    }
}
