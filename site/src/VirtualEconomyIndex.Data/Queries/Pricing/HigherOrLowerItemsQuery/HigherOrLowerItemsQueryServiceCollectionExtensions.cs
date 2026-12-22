#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

public static class HigherOrLowerItemsQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IHigherOrLowerItemsQuery"/> (scoped) and the query infrastructure. Safe to call many times.</summary>
    public static IServiceCollection AddHigherOrLowerItemsQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IHigherOrLowerItemsQuery, HigherOrLowerItemsQuery>();
        return services;
    }
}
