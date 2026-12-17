using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Fees;

public static class MarketplaceFeesServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IMarketplaceFeeScheduleProvider"/> as a singleton. Safe to call many times.</summary>
    public static IServiceCollection AddMarketplaceFees(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IMarketplaceFeeScheduleProvider, ConfigurationMarketplaceFeeScheduleProvider>();
        return services;
    }
}
