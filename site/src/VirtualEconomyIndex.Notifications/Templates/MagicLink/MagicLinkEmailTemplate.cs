using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.MagicLink;

/// <summary>The sign-in link. Payload: <see cref="MagicLinkPayload"/>.</summary>
public sealed class MagicLinkEmailTemplate(
    IStringLocalizer<MagicLinkEmailTemplate> text,
    IStringLocalizer<NotificationsText> sharedText,
    IOptions<NotificationsOptions> options) : INotificationTemplate
{
    public string TemplateName => NotificationTemplateNames.MagicLink;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var values = NotificationPayload.Read<MagicLinkPayload>(payload);
        var alert = values.AlertSummary;
        var (textBody, htmlBody) = EmailLayout.Build(
            sharedText["SiteName"].Value,
            text[alert is null ? "Heading" : "HeadingAlert"].Value,
            alert is null ? [text["Expiry", values.ExpiryMinutes].Value] : [text["AlertSummary", alert].Value, text["Expiry", values.ExpiryMinutes].Value],
            new EmailLink(text[alert is null ? "Action" : "ActionAlert"].Value, options.Value.BuildUrl(values.ConfirmPath)),
            [],
            text["Footer"].Value);
        return new NotificationMessage(recipientAddress, text[alert is null ? "Subject" : "SubjectAlert"].Value, textBody, htmlBody);
    }
}
