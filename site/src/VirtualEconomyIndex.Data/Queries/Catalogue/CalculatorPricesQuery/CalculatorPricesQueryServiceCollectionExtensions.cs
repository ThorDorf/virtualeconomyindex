using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Fees;

namespace VirtualEconomyIndex.Data.Queries;

public static class CalculatorPricesQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ICalculatorPricesQuery"/> (scoped) with the query infrastructure and the fee schedule provider. Safe to call many times.</summary>
    public static IServiceCollection AddCalculatorPricesQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddMarketplaceFees();
        services.AddScoped<ICalculatorPricesQuery, CalculatorPricesQuery>();
        return services;
    }
}
