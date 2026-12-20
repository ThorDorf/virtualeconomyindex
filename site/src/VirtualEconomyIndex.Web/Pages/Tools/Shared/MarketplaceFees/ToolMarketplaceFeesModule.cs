using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

public sealed class ToolMarketplaceFeesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IToolMarketplaceFeeProvider, ConfigurationToolMarketplaceFeeProvider>();
    }
}
