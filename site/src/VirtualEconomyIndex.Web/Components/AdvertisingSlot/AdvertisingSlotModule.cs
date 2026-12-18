using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>Registers the advertising slot container (design document section 3.5).</summary>
public sealed class AdvertisingSlotModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAdvertisingSlots(configuration);
    }
}
