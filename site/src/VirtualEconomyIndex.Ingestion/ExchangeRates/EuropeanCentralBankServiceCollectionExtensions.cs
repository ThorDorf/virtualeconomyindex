using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

public static class EuropeanCentralBankServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IExchangeRateSource"/> and its named client, built with the shared connector pipeline.</summary>
    public static IServiceCollection AddEuropeanCentralBank(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddConnectorHttpClient(configuration, EuropeanCentralBankClient.ConnectorName);
        services.TryAddSingleton<IExchangeRateSource, EuropeanCentralBankClient>();
        return services;
    }
}
