#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

public static class ItemPriceListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IItemPriceListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddItemPriceListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IItemPriceListQuery, ItemPriceListQuery>();
        return services;
    }
}
