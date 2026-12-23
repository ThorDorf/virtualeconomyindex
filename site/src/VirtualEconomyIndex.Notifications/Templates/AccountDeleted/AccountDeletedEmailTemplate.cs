using System.Text.Json;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.AccountDeleted;

/// <summary>Confirms that an account was deleted. It has no payload values.</summary>
public sealed class AccountDeletedEmailTemplate(IStringLocalizer<AccountDeletedEmailTemplate> text, IStringLocalizer<NotificationsText> sharedText) : INotificationTemplate
{
    public string TemplateName => NotificationTemplateNames.AccountDeleted;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var (textBody, htmlBody) = EmailLayout.Build(
            sharedText["SiteName"].Value,
            text["Heading"].Value,
            [text["Deleted"].Value, text["Backups"].Value],
            null,
            [],
            text["Footer"].Value);
        return new NotificationMessage(recipientAddress, text["Heading"].Value, textBody, htmlBody);
    }
}
