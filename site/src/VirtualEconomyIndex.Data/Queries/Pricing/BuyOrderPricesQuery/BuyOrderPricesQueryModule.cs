using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

public sealed class BuyOrderPricesQueryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IBuyOrderPricesQuery, BuyOrderPricesQuery>();
    }
}
