using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Notifications.Templates.AccountDeleted;
using VirtualEconomyIndex.Notifications.Templates.AlertTriggered;
using VirtualEconomyIndex.Notifications.Templates.MagicLink;

namespace VirtualEconomyIndex.Notifications.Delivery;

public static class NotificationsServiceCollectionExtensions
{
    /// <summary>Registers the switches, the templates and their registry. Each channel registers its own sender.</summary>
    public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<NotificationsOptions>()
            .Bind(configuration.GetSection(NotificationsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddSingleton<NotificationTemplateRegistry>();
        services.AddSingleton<INotificationTemplate, MagicLinkEmailTemplate>();
        services.AddSingleton<INotificationTemplate, AlertTriggeredEmailTemplate>();
        services.AddSingleton<INotificationTemplate, AccountDeletedEmailTemplate>();
        return services;
    }
}
