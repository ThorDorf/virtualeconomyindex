using System.Text.Json;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.WeeklyEmail;

/// <summary>The weekly email, which is written before it is queued because all readers get the same prices. Payload: <see cref="WeeklyEmailPayload"/>.</summary>
public sealed class WeeklyEmailTemplate : INotificationTemplate
{
    public string TemplateName => NotificationTemplateNames.WeeklyEmail;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var values = NotificationPayload.Read<WeeklyEmailPayload>(payload);
        return new NotificationMessage(recipientAddress, values.Subject, values.TextBody, values.HtmlBody, UnsubscribeUrl: values.UnsubscribeUrl, IsNewsletter: true);
    }
}
