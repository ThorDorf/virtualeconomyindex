using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.AccountServices.AccountDeletion;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

namespace VirtualEconomyIndex.Data.AccountServices;

public static class AccountServicesServiceCollectionExtensions
{
    /// <summary>Registers the account services that both the pages and the background jobs call.</summary>
    public static IServiceCollection AddAccountServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<INotificationOutboxWriter, NotificationOutboxWriter>();
        services.TryAddScoped<IAccountDeletionService, AccountDeletionService>();
        return services;
    }
}
