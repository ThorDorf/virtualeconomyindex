using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

public static class AdvertisingSlotServiceCollectionExtensions
{
    /// <summary>Binds <see cref="AdvertisingSlotOptions"/> and registers the default policy, widths and promotion unless others are registered already.</summary>
    public static IServiceCollection AddAdvertisingSlots(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AdvertisingSlotOptions>()
            .Bind(configuration.GetSection(AdvertisingSlotOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<IAdvertisingSlotPolicy, DefaultAdvertisingSlotPolicy>();
        services.TryAddScoped<IAdvertisingSlotBreakpointProvider, DefaultAdvertisingSlotBreakpointProvider>();
        services.TryAddScoped<IHousePromotionProvider, DefaultHousePromotionProvider>();
        return services;
    }
}
