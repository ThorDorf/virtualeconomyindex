using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.TradeUnits;

/// <summary>Registers prices in the item that players pay with (EXP-004).</summary>
public sealed class TradeUnitsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddTradeUnits(configuration);
    }
}
