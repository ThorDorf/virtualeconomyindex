namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The names stored in <c>notification_outbox.template_name</c>. Each has a template in the Notifications project.</summary>
public static class NotificationTemplateNames
{
    public const string MagicLink = "MagicLink";

    public const string AlertTriggered = "AlertTriggered";

    public const string ItemsMoved = "ItemsMoved";

    public const string AccountDeleted = "AccountDeleted";

    public const string NewsletterConfirmation = "NewsletterConfirmation";

    public const string WeeklyEmail = "WeeklyEmail";

    public const string VisitorReport = "VisitorReport";

    /// <summary>The payload of these holds a link that works for whoever has it, so it is erased once the message has left.</summary>
    public static bool HoldsSecretLink(string templateName) => templateName is MagicLink or NewsletterConfirmation or WeeklyEmail or ItemsMoved;
}
