using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

public static class AdvertisingSlotServiceCollectionExtensions
{
    /// <summary>Binds <see cref="AdvertisingSlotOptions"/> and registers <see cref="DefaultAdvertisingSlotPolicy"/> unless a policy is already registered.</summary>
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
        return services;
    }
}
