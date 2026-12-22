using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>Registers the price history and statistic sections of the item page (task WEB-021).</summary>
public sealed class PriceHistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemsPriceHistory(configuration);
    }
}
