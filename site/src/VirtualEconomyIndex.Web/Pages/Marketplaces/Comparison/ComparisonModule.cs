using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>Registers the page that compares two marketplaces (task WEB-038).</summary>
public sealed class ComparisonModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMarketplacesProfile(configuration);
        services.AddMarketplaceVersusQuery(configuration);
    }
}
