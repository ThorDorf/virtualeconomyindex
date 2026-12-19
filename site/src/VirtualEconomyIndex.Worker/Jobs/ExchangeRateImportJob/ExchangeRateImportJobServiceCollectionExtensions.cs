using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

public static class ExchangeRateImportJobServiceCollectionExtensions
{
    /// <summary>Registers both jobs: <see cref="ExchangeRateImportJob"/> and <see cref="ExchangeRateSecondImportJob"/>.</summary>
    public static IServiceCollection AddExchangeRateImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ExchangeRateImportJobOptions>()
            .Bind(configuration.GetSection(ExchangeRateImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddBackgroundJob<ExchangeRateImportJob>();
        services.AddBackgroundJob<ExchangeRateSecondImportJob>();
        return services;
    }
}
