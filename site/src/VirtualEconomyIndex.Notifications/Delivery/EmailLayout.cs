using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>
/// The one frame of every email that is not the weekly one: an item large on its colour, or a heading; short paragraphs, one button
/// and quiet links, as HTML with inline styles (mail programs drop style sheets) and as plain text. Every value is encoded here,
/// so templates pass plain text.
/// </summary>
public static class EmailLayout
{
    /// <summary>The colour behind a picture without one of its own.</summary>
    public const string NeutralGround = "#ececef";

    private const string FontFamily = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";
    private const string Ink = "#1d1d1f";
    private const string QuietInk = "#6e6e73";

    /// <summary>Builds both bodies.</summary>
    /// <param name="siteName">The name above everything.</param>
    /// <param name="heading">The first line, large.</param>
    /// <param name="paragraphs">The text, one entry per paragraph.</param>
    /// <param name="action">The one button, or null.</param>
    /// <param name="links">Quiet links below the button.</param>
    /// <param name="footer">Why the reader gets this email.</param>
    /// <param name="item">The item the email is about, or null.</param>
    /// <param name="otherItems">Smaller items below it.</param>
    public static (string Text, string Html) Build(
        string siteName,
        string heading,
        IReadOnlyList<string> paragraphs,
        EmailLink? action,
        IReadOnlyList<EmailLink> links,
        string footer,
        EmailItem? item = null,
        IReadOnlyList<EmailItem>? otherItems = null)
    {
        ArgumentNullException.ThrowIfNull(paragraphs);
        ArgumentNullException.ThrowIfNull(links);

        return (
            BuildText(siteName, heading, paragraphs, action, links, footer, item, otherItems ?? []),
            BuildHtml(siteName, heading, paragraphs, action, links, footer, item, otherItems ?? []));
    }

    private static string BuildText(string siteName, string heading, IReadOnlyList<string> paragraphs, EmailLink? action, IReadOnlyList<EmailLink> links, string footer, EmailItem? item, IReadOnlyList<EmailItem> otherItems)
    {
        var text = new StringBuilder().Append(heading).Append("\n\n");
        if (item is not null)
        {
            text.Append(item.Name).Append('\n').Append(item.Number).Append('\n').Append(item.Note).Append(item.Note is null ? string.Empty : "\n").Append('\n');
        }

        foreach (var other in otherItems)
        {
            text.Append(CultureInfo.InvariantCulture, $"{other.Name}: {other.Number} {other.Note}\n{other.Url}\n\n");
        }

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

    private static string BuildHtml(string siteName, string heading, IReadOnlyList<string> paragraphs, EmailLink? action, IReadOnlyList<EmailLink> links, string footer, EmailItem? item, IReadOnlyList<EmailItem> otherItems)
    {
        var body = new StringBuilder($"<h1 style=\"margin:0 0 24px;font-size:28px;line-height:34px;font-weight:700;letter-spacing:-0.02em;color:{Ink}\">{Encode(heading)}</h1>");
        if (item is not null)
        {
            body.Append(ItemHtml(item));
        }

        foreach (var other in otherItems)
        {
            body.Append(OtherItemHtml(other));
        }

        if (action is not null)
        {
            body.Append(CultureInfo.InvariantCulture, $"<p style=\"margin:28px 0\"><a href=\"{Encode(action.Url)}\" style=\"display:inline-block;padding:16px 36px;border-radius:999px;background:{Ink};color:#ffffff;font-size:18px;line-height:22px;font-weight:600;text-decoration:none\">{Encode(action.Text)}</a></p>");
        }

        foreach (var paragraph in paragraphs)
        {
            body.Append(CultureInfo.InvariantCulture, $"<p style=\"margin:0 0 8px;font-size:16px;line-height:24px;color:{Ink}\">{Encode(paragraph)}</p>");
        }

        if (links.Count > 0)
        {
            body.Append("<p style=\"margin:20px 0 0;font-size:15px;line-height:24px\">")
                .AppendJoin(" &nbsp;&nbsp; ", links.Select(link => $"<a href=\"{Encode(link.Url)}\" style=\"color:{Ink}\">{Encode(link.Text)}</a>"))
                .Append("</p>");
        }

        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light"><meta name="supported-color-schemes" content="light"><title>{Encode(heading)}</title></head>
            <body style="margin:0;padding:0;background:#ffffff;font-family:{FontFamily}">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:24px 16px 40px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px"><tr><td align="center">
            <p style="margin:0 0 28px;font-size:15px;line-height:20px;font-weight:600;color:{QuietInk}">{Encode(siteName)}</p>
            {body}
            <p style="margin:40px 0 0;font-size:13px;line-height:20px;color:{QuietInk}">{Encode(footer)}</p>
            </td></tr></table>
            </td></tr></table>
            </body>
            </html>
            """;
    }

    private static string ItemHtml(EmailItem item)
    {
        var picture = item.PictureUrl is null
            ? string.Empty
            : $"<img src=\"{Encode(item.PictureUrl)}\" alt=\"\" width=\"300\" style=\"display:block;width:100%;max-width:300px;height:auto;margin:0 auto 12px;border:0\">";
        var note = item.Note is null ? string.Empty : $"<p style=\"margin:6px 0 0;font-size:17px;line-height:24px;color:{Ink}\">{Encode(item.Note)}</p>";
        var ink = item.Ground == NeutralGround || IsLight(item.Ground) ? Ink : "#ffffff";
        var card = $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{item.Ground};border-radius:28px"><tr><td align="center" style="padding:28px 20px 30px">
            {picture}
            <p style="margin:0;font-size:18px;line-height:24px;font-weight:600;color:{ink}">{Encode(item.Name)}</p>
            <p style="margin:8px 0 0;font-size:36px;line-height:42px;font-weight:700;letter-spacing:-0.03em;color:{ink}">{Encode(item.Number)}</p>
            {note.Replace(Ink, ink, StringComparison.Ordinal)}
            </td></tr></table>
            """;
        return item.Url is null ? card : $"<a href=\"{Encode(item.Url)}\" style=\"display:block;text-decoration:none\">{card}</a>";
    }

    /// <summary>One line: a small picture on its colour, the name, and at the end the number above its note.</summary>
    private static string OtherItemHtml(EmailItem item)
    {
        var picture = item.PictureUrl is null
            ? string.Empty
            : $"<img src=\"{Encode(item.PictureUrl)}\" alt=\"\" width=\"48\" style=\"display:block;width:48px;height:auto;max-height:48px;margin:0 auto;border:0\">";
        var row = $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin-top:12px"><tr>
            <td width="64" height="64" align="center" valign="middle" style="width:64px;height:64px;background:{item.Ground};border-radius:16px">{picture}</td>
            <td align="left" style="padding:0 12px;font-size:16px;line-height:22px;font-weight:600;color:{Ink}">{Encode(item.Name)}</td>
            <td align="right" style="font-size:16px;line-height:22px;color:{Ink};white-space:nowrap"><strong>{Encode(item.Number)}</strong><br>{Encode(item.Note ?? string.Empty)}</td>
            </tr></table>
            """;
        return item.Url is null ? row : $"<a href=\"{Encode(item.Url)}\" style=\"display:block;text-decoration:none\">{row}</a>";
    }

    /// <summary>The ground of a photograph is the only dark one.</summary>
    private static bool IsLight(string colour) => colour is ['#', >= '8', ..];

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);
}
