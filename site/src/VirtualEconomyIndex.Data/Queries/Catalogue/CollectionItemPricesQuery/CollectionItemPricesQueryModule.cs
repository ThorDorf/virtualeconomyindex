#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public sealed class CollectionItemPricesQueryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDailyClosesQuery(configuration);
        services.TryAddScoped<ICollectionItemPricesQuery, CollectionItemPricesQuery>();
    }
}
