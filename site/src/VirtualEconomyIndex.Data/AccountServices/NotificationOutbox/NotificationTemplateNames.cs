namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The names stored in <c>notification_outbox.template_name</c>. Each has a template in the Notifications project.</summary>
public static class NotificationTemplateNames
{
    public const string MagicLink = "MagicLink";

    public const string AlertTriggered = "AlertTriggered";

    public const string AccountDeleted = "AccountDeleted";
}
