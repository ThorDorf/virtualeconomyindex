using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.NewsletterConfirmation;

/// <summary>The email that asks whether the weekly email is really wanted. Payload: <see cref="NewsletterConfirmationPayload"/>.</summary>
public sealed class NewsletterConfirmationEmailTemplate(
    IStringLocalizer<NewsletterConfirmationEmailTemplate> text,
    IStringLocalizer<NotificationsText> sharedText,
    IOptions<NotificationsOptions> options) : INotificationTemplate
{
    public string TemplateName => NotificationTemplateNames.NewsletterConfirmation;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var values = NotificationPayload.Read<NewsletterConfirmationPayload>(payload);
        var (textBody, htmlBody) = EmailLayout.Build(
            sharedText["SiteName"].Value,
            text["Heading"].Value,
            [text["Lead"].Value],
            new EmailLink(text["Action"].Value, options.Value.BuildUrl(values.ConfirmPath)),
            [],
            text["Footer"].Value);
        return new NotificationMessage(recipientAddress, text["Subject"].Value, textBody, htmlBody);
    }
}
