#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class VariantPageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IVariantPageQuery"/> (scoped), the query infrastructure and the marketplace comparison. Safe to call many times.</summary>
    public static IServiceCollection AddVariantPageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddMarketplaceComparisonQuery(configuration);
        services.TryAddScoped<IVariantPageQuery, VariantPageQuery>();
        return services;
    }
}
