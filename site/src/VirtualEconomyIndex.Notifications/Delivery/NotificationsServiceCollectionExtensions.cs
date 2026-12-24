using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Notifications.Templates.AccountDeleted;
using VirtualEconomyIndex.Notifications.Templates.AlertTriggered;
using VirtualEconomyIndex.Notifications.Templates.ItemsMoved;
using VirtualEconomyIndex.Notifications.Templates.MagicLink;
using VirtualEconomyIndex.Notifications.Templates.NewsletterConfirmation;
using VirtualEconomyIndex.Notifications.Templates.VisitorReport;
using VirtualEconomyIndex.Notifications.Templates.WeeklyEmail;

namespace VirtualEconomyIndex.Notifications.Delivery;

public static class NotificationsServiceCollectionExtensions
{
    /// <summary>The folder of the texts, the same in every project.</summary>
    private const string ResourcesPath = "Resources";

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
        services.AddLocalization(options => options.ResourcesPath = ResourcesPath);
        services.TryAddSingleton<NotificationTemplateRegistry>();
        services.AddSingleton<INotificationTemplate, MagicLinkEmailTemplate>();
        services.AddSingleton<INotificationTemplate, AlertTriggeredEmailTemplate>();
        services.AddSingleton<INotificationTemplate, ItemsMovedEmailTemplate>();
        services.AddSingleton<INotificationTemplate, AccountDeletedEmailTemplate>();
        services.AddSingleton<INotificationTemplate, NewsletterConfirmationEmailTemplate>();
        services.AddSingleton<INotificationTemplate, WeeklyEmailTemplate>();
        services.AddSingleton<INotificationTemplate, VisitorReportEmailTemplate>();
        return services;
    }
}
