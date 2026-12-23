#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

internal static class MarketplaceGapOptionsServiceCollectionExtensions
{
    /// <summary>Binds <see cref="MarketplaceGapOptions"/>. Safe to call many times.</summary>
    public static IServiceCollection AddMarketplaceGapOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<MarketplaceGapOptions>()
            .Bind(configuration.GetSection(MarketplaceGapOptions.SectionName))
            .Validate(options => options.MaximumFactorFromReferencePrice > 1m, "MarketplaceGaps:MaximumFactorFromReferencePrice must be above 1.")
            .ValidateOnStart();
        return services;
    }
}
