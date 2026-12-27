using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Notifications.Delivery;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>
/// Writes the weekly email: the move of the week large on its own colour, the other moves as cards, and the watchlist of the reader.
/// Tables and inline styles, because mail programs drop everything else. Every value is encoded here.
/// </summary>
public sealed class WeeklyEmailComposer(
    IStringLocalizer<WeeklyEmailText> text,
    IPriceTextFormatter formatter,
    IItemImageUrlProvider imageUrlProvider,
    IItemPictureColour pictureColour,
    EmailGround ground,
    IOptions<NotificationsOptions> notificationsOptions)
{
    public const int LeadPictureWidth = 512;

    /// <summary>The width of a picture in a small card.</summary>
    public const int CardPictureWidth = 256;
    private const int CardsInRow = 2;
    private const string CampaignQuery = "?utm_source=weekly&utm_medium=email";
    private const string MoversPath = "/movers/";
    private const string IndexPathPrefix = "/indexes/";
    private const string WatchlistPath = "/account/watchlist/";
    private const string WatchlistPlace = "[[watchlist]]";
    private const string UnsubscribePlace = "[[unsubscribe]]";
    private const string TimeFormat = "d MMMM yyyy, HH:mm 'UTC'";
    private const string FontFamily = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";
    private const string Ink = "#1d1d1f";
    private const string QuietInk = "#6e6e73";
    private const string UpColour = "#0a7a3b";
    private const string DownColour = "#c4261d";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public WeeklyEmailDraft Compose(WeeklyEmailContent content, DateTime pricesAtUtc)
    {
        ArgumentNullException.ThrowIfNull(content);
        var lead = Card.Of(content.Lead);
        var subject = text[lead.ChangePercent > 0 ? "SubjectUp" : "SubjectDown", lead.FullName, Percent(lead.ChangePercent)].Value;
        var disclaimer = text["Disclaimer", pricesAtUtc.ToString(TimeFormat, Culture)].Value;

        // "Also" belongs only to the list that goes the way of the item on top.
        var (up, down) = lead.ChangePercent > 0 ? (text["AlsoUp"].Value, text["Down"].Value) : (text["Up"].Value, text["AlsoDown"].Value);

        var html = new StringBuilder(LeadHtml(lead));
        html.Append(WatchlistPlace)
            .Append(SectionHtml(up, content.Up.Select(Card.Of)))
            .Append(SectionHtml(down, content.Down.Select(Card.Of)));
        var plain = new StringBuilder(Line(lead)).Append('\n').Append(WatchlistPlace)
            .Append(SectionText(up, content.Up.Select(Card.Of)))
            .Append(SectionText(down, content.Down.Select(Card.Of)));
        if (content.Indexes.Count > 0)
        {
            html.Append(HeadingHtml(text["Indexes"].Value)).Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");
            plain.Append('\n').Append(text["Indexes"].Value).Append('\n');
            foreach (var index in content.Indexes)
            {
                var (value, change) = (index.CurrentValue!.Value.ToString("N0", Culture), index.Change7DaysPercent!.Value);
                html.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"padding:10px 0;font-size:17px;line-height:24px\"><a href=\"{Url(IndexPathPrefix + index.Slug + "/")}\" style=\"color:{Ink};text-decoration:none\">{Encode(index.Name)}</a></td><td align=\"right\" style=\"padding:10px 0;font-size:17px;line-height:24px;white-space:nowrap;color:{Ink}\"><strong>{value}</strong> &nbsp;{ChangeHtml(change)}</td></tr>");
                plain.Append(index.Name).Append(": ").Append(value).Append(", ").Append(formatter.FormatChangePercent(change)).Append('\n');
            }

            html.Append("</table>");
        }

        html.Append(CultureInfo.InvariantCulture, $"<p style=\"margin:40px 0 0;text-align:center\"><a href=\"{Url(MoversPath)}\" style=\"display:inline-block;padding:15px 30px;border-radius:999px;background:{Ink};color:#ffffff;font-size:17px;line-height:22px;font-weight:600;text-decoration:none\">{Encode(text["Action"].Value)}</a></p>");
        plain.Append('\n').Append(text["Action"].Value).Append(": ").Append(PlainUrl(MoversPath)).Append("\n\n-- \n")
            .Append(text["Footer"].Value).Append('\n').Append(text["Unsubscribe"].Value).Append(": ").Append(UnsubscribePlace).Append('\n').Append(disclaimer).Append('\n');
        return new WeeklyEmailDraft(subject, plain.ToString(), FrameHtml(subject, html.ToString(), disclaimer));
    }

    /// <summary>The email of one reader.</summary>
    public WeeklyEmailPayload Personalise(WeeklyEmailDraft draft, IReadOnlyList<WeeklyWatchedItem> watchlist, string unsubscribePath)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(watchlist);
        var unsubscribeUrl = notificationsOptions.Value.BuildUrl(unsubscribePath);
        var cards = watchlist.Select(Card.Of).ToList();
        var heading = text["Watchlist"].Value;
        return new WeeklyEmailPayload(
            draft.Subject,
            draft.TextBody
                .Replace(WatchlistPlace, cards.Count == 0 ? string.Empty : SectionText(heading, cards), StringComparison.Ordinal)
                .Replace(UnsubscribePlace, unsubscribeUrl, StringComparison.Ordinal),
            draft.HtmlBody
                .Replace(WatchlistPlace, cards.Count == 0 ? string.Empty : SectionHtml(heading, cards, WatchlistPath), StringComparison.Ordinal)
                .Replace(UnsubscribePlace, Encode(unsubscribeUrl), StringComparison.Ordinal),
            unsubscribeUrl);
    }

    /// <summary>The text without the places that are filled for each reader.</summary>
    public static string PreviewText(string textBody)
    {
        ArgumentNullException.ThrowIfNull(textBody);
        return textBody.Replace(WatchlistPlace, string.Empty, StringComparison.Ordinal).Replace(UnsubscribePlace, "…", StringComparison.Ordinal);
    }

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    private static string Percent(decimal change) => Math.Abs(change).ToString(Math.Abs(change) < 10 ? "0.0" : "0", Culture) + "%";

    private string PlainUrl(string path) => notificationsOptions.Value.BuildUrl(path + CampaignQuery);

    private string Url(string path) => Encode(PlainUrl(path));

    /// <summary>The page of an item over the week of which the email prints the change.</summary>
    private string CardUrl(Card card) => PlainUrl(card.PagePath) + "&" + ChartRangeLinks.RangeParameter + "=" + ChartRangeLinks.Value(ChartRange.SevenDays);

    private string Line(Card card) =>
        $"{card.FullName}: {formatter.FormatPrice(card.Price, card.CurrencyCode)}, {formatter.FormatChangePercent(card.ChangePercent)}\n{CardUrl(card)}\n";

    private string SectionText(string heading, IEnumerable<Card> cards) => "\n" + heading + "\n" + string.Concat(cards.Select(Line));

    private string LeadHtml(Card card)
    {
        var change = Encode(text[card.ChangePercent > 0 ? "ThisWeekUp" : "ThisWeekDown", Percent(card.ChangePercent)].Value);
        return $"""
            <a href="{Encode(CardUrl(card))}" style="display:block;color:{Ink};text-decoration:none">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Ground(card)};border-radius:28px"><tr><td align="center" style="padding:32px 20px 34px">
            {PictureHtml(card, LeadPictureWidth, "width:100%;max-width:400px;height:auto")}
            <h1 style="margin:18px 0 0;font-size:24px;line-height:30px;font-weight:600;letter-spacing:-0.01em;color:{Ink}">{Encode(card.Name)}</h1>
            {VersionHtml(card.VersionLabel, 17)}
            <p style="margin:12px 0 0;font-size:48px;line-height:54px;font-weight:700;letter-spacing:-0.03em;color:{Ink}">{Encode(formatter.FormatPrice(card.Price, card.CurrencyCode))}</p>
            <p style="margin:6px 0 0;font-size:20px;line-height:28px;font-weight:600;color:{Ink}">{change}</p>
            </td></tr></table></a>
            """;
    }

    private string SectionHtml(string heading, IEnumerable<Card> cards, string? headingPath = null)
    {
        var html = new StringBuilder(HeadingHtml(heading, headingPath)).Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout:fixed\">");
        foreach (var row in cards.Chunk(CardsInRow))
        {
            html.Append("<tr>");
            for (var column = 0; column < CardsInRow; column++)
            {
                html.Append("<td width=\"50%\" valign=\"top\" style=\"padding:0 ").Append(column == 0 ? "8px 24px 0" : "0 24px 8px").Append("\">")
                    .Append(column < row.Length ? CardHtml(row[column]) : string.Empty)
                    .Append("</td>");
            }

            html.Append("</tr>");
        }

        return html.Append("</table>").ToString();
    }

    private string CardHtml(Card card)
    {
        // A photograph with a background of its own goes to the edges of its tile, as on the site.
        var (padding, picture) = pictureColour.IsFramed(card.ImageSourceUrl)
            ? ("0", PictureHtml(card, CardPictureWidth, "width:100%;height:auto"))
            : ("10px", PictureHtml(card, CardPictureWidth, "max-width:100%;max-height:130px;width:auto;height:auto"));
        return $"""
            <a href="{Encode(CardUrl(card))}" style="display:block;color:{Ink};text-decoration:none">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Ground(card)};border-radius:20px"><tr><td align="center" valign="middle" height="150" style="height:150px;padding:{padding}">{picture}</td></tr></table>
            <p style="margin:12px 0 0;font-size:16px;line-height:21px;font-weight:600;color:{Ink}">{Encode(card.Name)}</p>
            {VersionHtml(card.VersionLabel, 14)}
            <p style="margin:4px 0 0;font-size:16px;line-height:22px;color:{Ink}">{Encode(formatter.FormatPrice(card.Price, card.CurrencyCode))} &nbsp;{ChangeHtml(card.ChangePercent)}</p></a>
            """;
    }

    private static string VersionHtml(string? versionLabel, int size) => versionLabel is null
        ? string.Empty
        : string.Create(CultureInfo.InvariantCulture, $"<p style=\"margin:2px 0 0;font-size:{size}px;line-height:{size + 6}px;color:{QuietInk}\">{Encode(versionLabel)}</p>");

    private string ChangeHtml(decimal change) =>
        $"<span style=\"font-weight:600;white-space:nowrap;color:{(change > 0 ? UpColour : DownColour)}\">{Encode(formatter.FormatChangePercent(change))}</span>";

    private string HeadingHtml(string heading, string? path = null) =>
        $"<h2 style=\"margin:44px 0 18px;font-size:26px;line-height:32px;font-weight:700;letter-spacing:-0.02em;color:{Ink}\">{(path is null ? Encode(heading) : $"<a href=\"{Url(path)}\" style=\"color:{Ink};text-decoration:none\">{Encode(heading)}</a>")}</h2>";

    private string PictureHtml(Card card, int width, string style)
    {
        var address = imageUrlProvider.GetUrl(card.ImageSourceUrl, width);
        if (address is null)
        {
            return string.Empty;
        }

        var absolute = address.StartsWith('/') ? notificationsOptions.Value.BuildUrl(address) : address;
        return $"<img src=\"{Encode(absolute)}\" alt=\"{Encode(card.Name)}\" style=\"display:block;margin:0 auto;border:0;{style}\">";
    }

    private string Ground(Card card) => ground.ColourOf(card.ImageSourceUrl, card.GameSlug);

    private string FrameHtml(string subject, string body, string disclaimer) => $"""
        <!DOCTYPE html>
        <html lang="en">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light"><meta name="supported-color-schemes" content="light"><title>{Encode(subject)}</title></head>
        <body style="margin:0;padding:0;background:#ffffff;font-family:{FontFamily}">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:24px 16px 40px">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px"><tr><td>
        <p style="margin:0 0 18px;text-align:center;font-size:15px;line-height:20px;font-weight:600"><a href="{Url("/")}" style="color:{QuietInk};text-decoration:none">{Encode(text["SiteName"].Value)}</a></p>
        {body}
        <p style="margin:44px 0 0;text-align:center;font-size:13px;line-height:20px;color:{QuietInk}">{Encode(text["Footer"].Value)}<br><a href="{UnsubscribePlace}" style="color:{QuietInk}">{Encode(text["Unsubscribe"].Value)}</a><br>{Encode(disclaimer)}</p>
        </td></tr></table>
        </td></tr></table>
        </body>
        </html>
        """;

    private sealed record Card(string Name, string? VersionLabel, string PagePath, string? ImageSourceUrl, string GameSlug, string CurrencyCode, decimal Price, decimal ChangePercent)
    {
        public string FullName => VersionLabel is null ? Name : $"{Name} ({VersionLabel})";

        public static Card Of(Data.Queries.Pricing.WeeklyMoveReadModel move) =>
            new(move.ItemName, move.VersionLabel, move.PagePath, move.ImageSourceUrl, move.GameSlug, move.CurrencyCode, move.Price, move.ChangePercent);

        public static Card Of(WeeklyWatchedItem item) =>
            new(item.Name, item.VersionLabel, item.PagePath, item.ImageSourceUrl, item.GameSlug, item.CurrencyCode, item.Price, item.ChangePercent);
    }
}
