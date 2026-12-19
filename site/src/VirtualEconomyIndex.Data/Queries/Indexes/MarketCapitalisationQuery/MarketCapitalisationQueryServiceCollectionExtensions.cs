using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Indexes;
#pragma warning restore IDE0130

public static class MarketCapitalisationQueryServiceCollectionExtensions
{
    public static IServiceCollection AddMarketCapitalisationQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddScoped<IMarketCapitalisationQuery, MarketCapitalisationQuery>();
        return services;
    }
}
