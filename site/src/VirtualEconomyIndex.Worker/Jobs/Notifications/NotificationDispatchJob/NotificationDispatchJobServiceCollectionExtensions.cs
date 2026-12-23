using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

public static class NotificationDispatchJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="NotificationDispatchJob"/> and <see cref="INotificationDispatcher"/>. It needs <c>AddNotifications</c>.</summary>
    public static IServiceCollection AddNotificationDispatchJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<NotificationDispatchJobOptions>()
            .Bind(configuration.GetSection(NotificationDispatchJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<INotificationDispatcher, NotificationDispatcher>();
        services.AddBackgroundJob<NotificationDispatchJob>();
        return services;
    }
}
