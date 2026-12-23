using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>
/// The whole HTML document of a frame, in the look of an item stage. No script, picture, font or cookie, and one link: to the
/// page with the same figures.
/// </summary>
public sealed class EmbedDocument(IDisplayFormatter formatter, IAbsoluteUrlBuilder absoluteUrlBuilder, EmbedLinks links, IStringLocalizer<EmbedModule> text)
{
    private const int LineWidth = 1000;
    private const int LineHeight = 100;

    /// <summary>The empty edge the renderer leaves around a line.</summary>
    private const int LinePadding = 2;

    private static readonly string StyleSheet = ReadStyleSheet();

    /// <summary>Allows framing on every site and nothing but the one style sheet in the document.</summary>
    public static string ContentSecurityPolicy { get; } =
        "default-src 'none'; style-src 'sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(StyleSheet)))
        + "'; base-uri 'none'; form-action 'none'; frame-ancestors *";

    public string Render(EmbedChart chart, string theme)
    {
        ArgumentNullException.ThrowIfNull(chart);

        var body = new StringBuilder(4096);
        body.Append("<main><h1>").Append(Encode(chart.Name));
        if (chart.Detail is not null)
        {
            body.Append(" <span>").Append(Encode(chart.Detail)).Append("</span>");
        }

        body.Append("</h1><p class=\"value\">").Append(Encode(chart.ValueText));
        var change = PeriodChange.Over(chart.Points);
        if (change is not null)
        {
            body.Append(" <span class=\"change\">").Append(Encode(ChangeText(change))).Append("</span>");
        }

        body.Append("</p><p class=\"note\">").Append(Encode(chart.Note)).Append("</p></main>");
        var words = AppendGraph(body, chart);
        body.Append("<footer><span>").AppendJoin(' ', words.Select(part => "<b>" + Encode(part) + "</b>")).Append("</span>");
        AppendLink(body, chart.PagePath);
        return Wrap(chart.Name, theme, chart.HueStep is { } step ? "hue-" + step.ToString(CultureInfo.InvariantCulture) : "neutral", body.Append("</footer>").ToString());
    }

    /// <summary>The document of an item or index that is not on this site, or has no price.</summary>
    public string RenderNotFound(string theme)
    {
        var body = new StringBuilder("<p class=\"empty\">").Append(Encode(text["NotFound"].Value)).Append("</p><footer>");
        AppendLink(body, "/");
        return Wrap(text["NotFound"].Value, theme, "neutral", body.Append("</footer>").ToString());
    }

    private string ChangeText(PeriodChange change)
    {
        var arrow = formatter.GetChangeDirection(change.Percent) switch
        {
            ChangeDirection.Gain => "▲ ",
            ChangeDirection.Loss => "▼ ",
            _ => string.Empty,
        };
        return text["Change", arrow + formatter.FormatChangePercent(change.Percent), change.Days].Value;
    }

    /// <summary>Draws the line and returns the words below it, in parts that never break inside.</summary>
    private IReadOnlyList<string> AppendGraph(StringBuilder body, EmbedChart chart)
    {
        var line = SparklineRenderer.Render(GapFiller.Fill(chart.Points).Select(point => point.Value).ToList(), LineWidth, LineHeight);
        if (line.IsEmpty)
        {
            body.Append("<p class=\"empty\">").Append(Encode(text["NoHistory"].Value)).Append("</p>");
            return [];
        }

        var from = FormatDate(chart.Points[0].Date);
        var to = FormatDate(chart.Points[^1].Date);
        var low = chart.FormatValue(chart.Points.Min(point => point.Value));
        var high = chart.FormatValue(chart.Points.Max(point => point.Value));
        var right = LineWidth - LinePadding;
        var width = right - LinePadding;
        body.Append(CultureInfo.InvariantCulture, $"<svg viewBox=\"{LinePadding} 0 {width} {LineHeight}\" preserveAspectRatio=\"none\" role=\"img\"><title>");
        body.Append(Encode(text["ChartTitle", chart.Name].Value)).Append("</title><desc>");
        body.Append(Encode(text["GraphDescription", from, chart.FormatValue(chart.Points[0].Value), to, chart.FormatValue(chart.Points[^1].Value), low, high].Value));
        body.Append(CultureInfo.InvariantCulture, $"</desc><polygon class=\"ground\" points=\"{line.PolylinePoints} {right},{LineHeight} {LinePadding},{LineHeight}\"/>");
        body.Append(CultureInfo.InvariantCulture, $"<polyline class=\"line\" points=\"{line.PolylinePoints}\"/></svg>");
        return [text["Period", from, to].Value, text["LowAndHigh", low, high].Value];
    }

    private void AppendLink(StringBuilder body, string path) => body
        .Append("<a href=\"").Append(Encode(absoluteUrlBuilder.Build(path)))
        .Append("\" target=\"_blank\" rel=\"noopener\">").Append(Encode(links.SiteName)).Append("</a>");

    private static string Wrap(string title, string theme, string colour, string body) =>
        $"<!DOCTYPE html><html lang=\"en\" class=\"{theme}\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>{Encode(title)}</title><style>{StyleSheet}</style></head><body class=\"{colour}\">{body}</body></html>";

    private string FormatDate(DateOnly date) => formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    /// <summary>Line ends are made the same on every machine, so that the hash of the policy matches what is sent.</summary>
    private static string ReadStyleSheet()
    {
        using var stream = typeof(EmbedDocument).Assembly.GetManifestResourceStream("VirtualEconomyIndex.Web.Features.Embeds.embed.css")
            ?? throw new InvalidOperationException("The embedded file embed.css is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
