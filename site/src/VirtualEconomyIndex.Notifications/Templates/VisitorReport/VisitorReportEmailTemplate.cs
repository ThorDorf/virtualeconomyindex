using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Templates.VisitorReport;

/// <summary>The morning email to the owner: one large number and short lists. Payload: <see cref="VisitorReportPayload"/>.</summary>
public sealed class VisitorReportEmailTemplate(IStringLocalizer<NotificationsText> sharedText) : INotificationTemplate
{
    private const string FontFamily = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";
    private const string Ink = "#1d1d1f";
    private const string QuietInk = "#6e6e73";

    public string TemplateName => NotificationTemplateNames.VisitorReport;

    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public NotificationMessage Render(string recipientAddress, JsonElement payload)
    {
        var report = NotificationPayload.Read<VisitorReportPayload>(payload);
        return new NotificationMessage(recipientAddress, report.Subject, BuildText(report), BuildHtml(report, sharedText["SiteName"].Value));
    }

    private static string BuildText(VisitorReportPayload report)
    {
        var text = new StringBuilder().Append(report.Number).Append(' ').Append(report.Heading).Append('\n').Append(report.Lead).Append("\n\n");
        foreach (var section in report.Sections)
        {
            text.Append(section.Title.ToUpperInvariant()).Append('\n');
            foreach (var row in section.Rows)
            {
                text.Append(row.Value).Append("  ").Append(row.Name).Append(row.Note is null ? string.Empty : $" ({row.Note})").Append('\n');
            }

            text.Append('\n');
        }

        return text.Append(report.Footer).Append('\n').Append(report.PageUrl).Append('\n').ToString();
    }

    private static string BuildHtml(VisitorReportPayload report, string siteName)
    {
        var body = new StringBuilder();
        foreach (var section in report.Sections)
        {
            body.Append(CultureInfo.InvariantCulture, $"<h2 style=\"margin:36px 0 6px;font-size:20px;line-height:26px;font-weight:700;color:{Ink}\">{Encode(section.Title)}</h2><table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");
            foreach (var row in section.Rows)
            {
                var name = row.Url is null ? Encode(row.Name) : $"<a href=\"{Encode(row.Url)}\" style=\"color:{Ink};text-decoration:none\">{Encode(row.Name)}</a>";
                var note = row.Note is null ? string.Empty : $"<br><span style=\"font-size:14px;line-height:20px;color:{QuietInk}\">{Encode(row.Note)}</span>";
                body.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"padding:9px 16px 9px 0;font-size:16px;line-height:22px;color:{Ink};word-break:break-word\">{name}{note}</td><td align=\"right\" valign=\"top\" style=\"padding:9px 0;font-size:16px;line-height:22px;font-weight:600;color:{Ink};white-space:nowrap\">{Encode(row.Value)}</td></tr>");
            }

            body.Append("</table>");
        }

        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light"><title>{Encode(report.Subject)}</title></head>
            <body style="margin:0;padding:0;background:#ffffff;font-family:{FontFamily}">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:24px 20px 40px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px"><tr><td>
            <p style="margin:0 0 20px;font-size:15px;line-height:20px;font-weight:600;color:{QuietInk}">{Encode(siteName)}</p>
            <p style="margin:0;font-size:72px;line-height:76px;font-weight:700;letter-spacing:-0.04em;color:{Ink}">{Encode(report.Number)}</p>
            <h1 style="margin:0 0 12px;font-size:28px;line-height:34px;font-weight:700;letter-spacing:-0.02em;color:{Ink}">{Encode(report.Heading)}</h1>
            <p style="margin:0;font-size:16px;line-height:24px;color:{Ink}">{Encode(report.Lead)}</p>
            {body}
            <p style="margin:40px 0 0;font-size:13px;line-height:20px;color:{QuietInk}">{Encode(report.Footer)} <a href="{Encode(report.PageUrl)}" style="color:{QuietInk}">{Encode(report.PageUrl)}</a></p>
            </td></tr></table>
            </td></tr></table>
            </body>
            </html>
            """;
    }

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);
}
