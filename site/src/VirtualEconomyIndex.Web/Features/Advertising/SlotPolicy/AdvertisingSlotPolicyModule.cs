using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Features.Advertising.SlotPolicy;

/// <summary>Replaces the default policy of the slot component by the one that knows the types of pages.</summary>
public sealed class AdvertisingSlotPolicyModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.TryAddScoped<PageTypeAdvertisingSlotPolicy>();
        services.Replace(ServiceDescriptor.Scoped<IAdvertisingSlotPolicy>(provider => provider.GetRequiredService<PageTypeAdvertisingSlotPolicy>()));
        services.Replace(ServiceDescriptor.Scoped<IAdvertisingSlotBreakpointProvider>(provider => provider.GetRequiredService<PageTypeAdvertisingSlotPolicy>()));
    }
}
