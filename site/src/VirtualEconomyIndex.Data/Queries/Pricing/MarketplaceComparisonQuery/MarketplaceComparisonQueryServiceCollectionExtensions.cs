#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Fees;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

public static class MarketplaceComparisonQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IMarketplaceComparisonQuery"/> (scoped), the query infrastructure and the fee schedules. Safe to call many times.</summary>
    public static IServiceCollection AddMarketplaceComparisonQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddMarketplaceFees();
        services.TryAddScoped<IMarketplaceComparisonQuery, MarketplaceComparisonQuery>();
        return services;
    }
}
