using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.AlertTriggered;

/// <summary>
/// The email of a price alert (product specification section 6.3). Payload: <see cref="AlertTriggeredPayload"/>. It states each
/// price with its source and time (decision DATA-3) and gives no advice.
/// </summary>
public sealed class AlertTriggeredEmailTemplate(
    IStringLocalizer<AlertTriggeredEmailTemplate> text,
    IStringLocalizer<NotificationsText> sharedText,
    IOptions<NotificationsOptions> options) : INotificationTemplate
{
    private const string CampaignQuery = "?utm_source=alert&utm_medium=email";
    private const string ManageAlertsPath = "/account/alerts/";
    private const string TimeFormat = "d MMM yyyy, HH:mm 'UTC'";
    private const string DateFormat = "d MMM yyyy";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public string TemplateName => NotificationTemplateNames.AlertTriggered;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var values = NotificationPayload.Read<AlertTriggeredPayload>(payload);
        var isAboutLowestAsk = values.PriceBasis == AlertPriceBasis.LowestAsk;
        var isAboutPrice = values.ConditionType is AlertConditionType.PriceBelow or AlertConditionType.PriceAbove;
        // The price it reached, not the price asked for: the two differ when it moved past in one step.
        var reached = (isAboutPrice ? isAboutLowestAsk ? values.LowestAskText : values.ReferencePriceText : null) ?? values.ThresholdText;
        var heading = text[(isAboutLowestAsk ? "HeadingLowest." : "Heading.") + values.ConditionType, values.ItemName, reached].Value;
        if (values.WindowKey is not null)
        {
            heading += text["Window." + values.WindowKey].Value;
        }

        var paragraphs = new List<string>();
        if (isAboutPrice)
        {
            paragraphs.Add(text["AskedFor", values.ThresholdText].Value);
        }

        if (values is { ReferencePriceText: { } referencePrice, ReferencePriceAtUtc: { } calculatedAtUtc })
        {
            paragraphs.Add(values.ChangeText is null
                ? text["ReferencePrice", referencePrice, Time(calculatedAtUtc)].Value
                : text["ReferencePriceWithChange", referencePrice, values.ChangeText, text["Window." + (values.WindowKey ?? AlertWindowKeys.Hours24)].Value, Time(calculatedAtUtc)].Value);
        }

        if (values is { LowestAskText: { } lowestAsk, LowestAskMarketplaceName: { } marketplaceName, LowestAskObservedAtUtc: { } observedAtUtc })
        {
            paragraphs.Add(text["LowestAsk", lowestAsk, marketplaceName, Time(observedAtUtc)].Value);
        }

        var settings = options.Value;
        var createdOn = values.AlertCreatedAtUtc.ToString(DateFormat, Culture);
        var (textBody, htmlBody) = EmailLayout.Build(
            sharedText["SiteName"].Value,
            heading,
            paragraphs,
            new EmailLink(text["ViewItem"].Value, settings.BuildUrl(values.ItemPath + CampaignQuery)),
            [new EmailLink(text["ManageAlerts"].Value, settings.BuildUrl(ManageAlertsPath + CampaignQuery))],
            text[values.IsRepeating ? "FooterRepeating" : "FooterOnce", createdOn].Value,
            PictureUrl(values.PictureAddress));
        return new NotificationMessage(recipientAddress, heading, textBody, htmlBody);
    }

    /// <summary>Null for a stored key that is no address, so that no email shows a broken picture.</summary>
    private string? PictureUrl(string? address) => address switch
    {
        ['/', ..] => options.Value.BuildUrl(address),
        not null when address.StartsWith("https://", StringComparison.Ordinal) => address,
        _ => null,
    };

    private static string Time(DateTime value) => value.ToString(TimeFormat, Culture);
}
