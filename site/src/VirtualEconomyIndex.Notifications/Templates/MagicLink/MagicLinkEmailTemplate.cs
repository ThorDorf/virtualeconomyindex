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
    IOptions<NotificationsOptions> options,
    IEmailGround? ground = null) : INotificationTemplate
{
    public string TemplateName => NotificationTemplateNames.MagicLink;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var values = NotificationPayload.Read<MagicLinkPayload>(payload);
        var alert = values.Alert;
        var suffix = alert is null ? string.Empty : "Alert";
        var link = options.Value.BuildUrl(values.ConfirmPath);
        var (textBody, htmlBody) = EmailLayout.Build(
            sharedText["SiteName"].Value,
            text["Heading" + suffix].Value,
            [text["Expiry", values.ExpiryMinutes].Value],
            new EmailLink(text["Action" + suffix].Value, link),
            [],
            text["Footer"].Value,
            alert is null ? null : new EmailItem(alert.ItemName, options.Value.BuildPictureUrl(alert.PictureAddress), ground?.ColourOf(alert.PictureAddress) ?? EmailLayout.NeutralGround, alert.Condition, Url: link));
        return new NotificationMessage(recipientAddress, alert is null ? text["Subject"].Value : text["SubjectAlert", alert.ItemName].Value, textBody, htmlBody);
    }
}
