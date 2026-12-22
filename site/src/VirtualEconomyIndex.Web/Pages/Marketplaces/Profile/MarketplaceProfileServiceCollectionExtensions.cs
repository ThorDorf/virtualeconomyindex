using VirtualEconomyIndex.Data.Queries.Marketplaces;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

public static class MarketplaceProfileServiceCollectionExtensions
{
    /// <summary>Registers the marketplace profile page's options and query (task WEB-036).</summary>
    public static IServiceCollection AddMarketplacesProfile(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<MarketplaceProfileOptions>()
            .Bind(configuration.GetSection(MarketplaceProfileOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddMarketplacePageQuery(configuration);
        services.AddMarketplaceListQuery(configuration);
        return services;
    }
}
