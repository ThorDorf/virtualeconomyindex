using System.Text;
using System.Text.Encodings.Web;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>
/// The one frame of every email: a heading, short paragraphs, one button and quiet links, as HTML with inline styles (mail
/// programs drop style sheets) and as plain text. The only picture it can hold is that of an item. Every value is encoded here, so templates pass plain text.
/// </summary>
public static class EmailLayout
{
    private const string FontFamily = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";

    /// <summary>Builds both bodies.</summary>
    /// <param name="siteName">The name above the heading.</param>
    /// <param name="heading">The first line, large.</param>
    /// <param name="paragraphs">The text, one entry per paragraph.</param>
    /// <param name="action">The one button, or null.</param>
    /// <param name="links">Quiet links below the button.</param>
    /// <param name="footer">Why the reader gets this email.</param>
    /// <param name="pictureUrl">A picture above the heading, or null.</param>
    public static (string Text, string Html) Build(
        string siteName,
        string heading,
        IReadOnlyList<string> paragraphs,
        EmailLink? action,
        IReadOnlyList<EmailLink> links,
        string footer,
        string? pictureUrl = null)
    {
        ArgumentNullException.ThrowIfNull(paragraphs);
        ArgumentNullException.ThrowIfNull(links);

        return (
            BuildText(siteName, heading, paragraphs, action, links, footer),
            BuildHtml(siteName, heading, paragraphs, action, links, footer, pictureUrl));
    }

    private static string BuildText(string siteName, string heading, IReadOnlyList<string> paragraphs, EmailLink? action, IReadOnlyList<EmailLink> links, string footer)
    {
        var text = new StringBuilder().Append(heading).Append("\n\n");
        foreach (var paragraph in paragraphs)
        {
            text.Append(paragraph).Append("\n\n");
        }

        foreach (var link in action is null ? links : [action, .. links])
        {
            text.Append(link.Text).Append(": ").Append(link.Url).Append("\n\n");
        }

        return text.Append("-- \n").Append(siteName).Append('\n').Append(footer).Append('\n').ToString();
    }

    private static string BuildHtml(string siteName, string heading, IReadOnlyList<string> paragraphs, EmailLink? action, IReadOnlyList<EmailLink> links, string footer, string? pictureUrl)
    {
        var encoder = HtmlEncoder.Default;
        var body = new StringBuilder();
        foreach (var paragraph in paragraphs)
        {
            body.Append("<p style=\"margin:0 0 16px;font-size:17px;line-height:26px;color:#1d1d1f\">").Append(encoder.Encode(paragraph)).Append("</p>");
        }

        if (action is not null)
        {
            body.Append("<p style=\"margin:28px 0\"><a href=\"").Append(encoder.Encode(action.Url))
                .Append("\" style=\"display:inline-block;padding:14px 28px;border-radius:999px;background:#1d1d1f;color:#ffffff;font-size:17px;font-weight:600;text-decoration:none\">")
                .Append(encoder.Encode(action.Text)).Append("</a></p>");
        }

        if (links.Count > 0)
        {
            body.Append("<p style=\"margin:0 0 16px;font-size:15px;line-height:24px\">")
                .AppendJoin(" &nbsp;&nbsp; ", links.Select(link =>
                    $"<a href=\"{encoder.Encode(link.Url)}\" style=\"color:#1d1d1f\">{encoder.Encode(link.Text)}</a>"))
                .Append("</p>");
        }

        var picture = pictureUrl is null
            ? string.Empty
            : $"<img src=\"{encoder.Encode(pictureUrl)}\" alt=\"\" style=\"display:block;width:100%;max-width:320px;height:auto;margin:0 auto 24px;border:0\">";
        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{encoder.Encode(heading)}</title></head>
            <body style="margin:0;padding:0;background:#f5f5f7;font-family:{FontFamily}">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f5f5f7"><tr><td align="center" style="padding:32px 16px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#ffffff;border-radius:18px"><tr><td style="padding:36px 32px">
            <p style="margin:0 0 20px;font-size:15px;font-weight:600;color:#6e6e73">{encoder.Encode(siteName)}</p>
            {picture}
            <h1 style="margin:0 0 20px;font-size:28px;line-height:34px;font-weight:700;letter-spacing:-0.02em;color:#1d1d1f">{encoder.Encode(heading)}</h1>
            {body}
            </td></tr></table>
            <p style="max-width:560px;margin:20px auto 0;font-size:13px;line-height:20px;color:#6e6e73">{encoder.Encode(footer)}</p>
            </td></tr></table>
            </body>
            </html>
            """;
    }
}
