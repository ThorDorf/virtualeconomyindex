using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.ItemsMoved;

/// <summary>The email about the items of a watchlist that moved a lot: the largest move large, the others below it. Payload: <see cref="ItemsMovedPayload"/>.</summary>
public sealed class ItemsMovedEmailTemplate(
    IStringLocalizer<ItemsMovedEmailTemplate> text,
    IStringLocalizer<NotificationsText> sharedText,
    IOptions<NotificationsOptions> options,
    IEmailGround? ground = null) : INotificationTemplate
{
    private const string CampaignQuery = "?utm_source=moves&utm_medium=email";
    private const string TimeFormat = "d MMM yyyy, HH:mm 'UTC'";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public string TemplateName => NotificationTemplateNames.ItemsMoved;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var values = NotificationPayload.Read<ItemsMovedPayload>(payload);
        if (values.Items.Count == 0)
        {
            throw new JsonException("No item moved");
        }

        var first = values.Items[0];
        var others = values.Items.Skip(1).ToList();
        var settings = options.Value;
        var heading = text[first.IsRise ? "HeadingUp" : "HeadingDown", first.Name, first.ChangeText].Value;
        var otherCount = others.Count + values.OtherCount;
        var subject = otherCount == 0 ? heading : text[otherCount == 1 ? "SubjectAndOne" : "SubjectAndMore", heading, otherCount].Value;
        var stopUrl = settings.BuildUrl(values.StopPath);
        var paragraphs = new List<string>();
        if (values.OtherCount > 0)
        {
            paragraphs.Add(text[values.OtherCount == 1 ? "OneMore" : "More", values.OtherCount].Value);
        }

        paragraphs.Add(text["Prices", values.PricesAtUtc.ToString(TimeFormat, Culture)].Value);
        var (textBody, htmlBody) = EmailLayout.Build(
            sharedText["SiteName"].Value,
            heading,
            paragraphs,
            new EmailLink(text["SeeItems"].Value, settings.BuildUrl(values.ListPath + CampaignQuery)),
            [new EmailLink(text["Stop"].Value, stopUrl)],
            text["Footer", values.SmallestMoveText].Value,
            ItemOf(first),
            [.. others.Select(ItemOf)]);
        return new NotificationMessage(recipientAddress, subject, textBody, htmlBody, UnsubscribeUrl: stopUrl);
    }

    private EmailItem ItemOf(ItemsMovedItem item) => new(
        item.Name,
        options.Value.BuildPictureUrl(item.PictureAddress),
        ground?.ColourOf(item.PictureAddress) ?? EmailLayout.NeutralGround,
        item.PriceText,
        text[item.IsRise ? "Up" : "Down", item.ChangeText].Value,
        options.Value.BuildUrl(item.Path + CampaignQuery));
}
