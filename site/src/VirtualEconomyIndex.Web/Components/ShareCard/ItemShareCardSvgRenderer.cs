using System.Globalization;
using System.Security;
using System.Text;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Web.Components.ShareCard;

/// <summary>One item of <see cref="ItemShareCardSvgRenderer.RenderPage"/>.</summary>
/// <param name="Picture">Its picture.</param>
/// <param name="Caption">The price or the change; null leaves it out.</param>
/// <param name="HasRisen">The arrow before the caption; null draws none.</param>
/// <param name="HueStep">The colour of its panel.</param>
public sealed record ShareCardPanel(ItemPicture Picture, string? Caption, bool? HasRisen, int HueStep);

/// <summary>
/// The share cards with item pictures, in the look of the playable games: each item large on one flat bright colour. They are seen
/// about 350 pixels wide between other messages, so nothing is smaller than a tenth of the height except the date.
/// Sizes and colours are literal, because the output is a picture and not a page.
/// </summary>
public static class ItemShareCardSvgRenderer
{
    /// <summary>The longest side a picture is read at.</summary>
    public const int PictureSide = 480;

    private const int Width = ShareCardSvgRenderer.Width;
    private const int Height = ShareCardSvgRenderer.Height;
    private const int Margin = 56;
    private const int FootHeight = 116;
    private const int FootTop = Height - FootHeight;
    private const int PanelPadding = 34;
    private const int CaptionRoom = 104;
    private const int CaptionSize = 68;
    private const int TitleSize = 56;
    private const int LogoSide = 60;
    private const string Gain = "#0b7a34";
    private const string Loss = "#c4162a";

    /// <summary>The logo as in <c>images/logo-mark.svg</c>.</summary>
    private const string Logo = "<rect width=\"32\" height=\"32\" rx=\"7\" fill=\"#0071e3\"/><polyline points=\"7,22 13,15 19,19 25,9\" fill=\"none\" stroke=\"#fff\" stroke-width=\"3\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>";

    /// <summary>One to four items side by side and the name of the page below them.</summary>
    public static string RenderPage(string title, IReadOnlyList<ShareCardPanel> panels)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(panels);
        var svg = Start();
        var panelWidth = (double)Width / panels.Count;
        for (var index = 0; index < panels.Count; index++)
        {
            Append(svg, $"<rect x=\"{index * panelWidth:0.#}\" width=\"{panelWidth + 1:0.#}\" height=\"{FootTop}\" fill=\"{ShareCardPalette.Bright(panels[index].HueStep)}\"/>");
        }

        // The pictures of one card stand on one line, so the room for the captions is the same for all.
        var captionRoom = panels.Any(panel => panel.Caption is not null) ? CaptionRoom : 0;
        svg.Append("<g filter=\"url(#shadow)\">");
        for (var index = 0; index < panels.Count; index++)
        {
            AppendPicture(svg, panels[index].Picture, index * panelWidth + PanelPadding, PanelPadding, panelWidth - 2 * PanelPadding, FootTop - 2 * PanelPadding - captionRoom);
        }

        svg.Append("</g>");
        for (var index = 0; index < panels.Count; index++)
        {
            if (panels[index].Caption is { } caption)
            {
                AppendCaption(svg, caption, panels[index].HasRisen, (index + 0.5) * panelWidth, panelWidth - 2 * PanelPadding);
            }
        }

        AppendFoot(svg, title, null);
        return svg.Append("</svg>").ToString();
    }

    /// <summary>One item: its picture on the left, the name, the price, the change and the line of the price on the right.</summary>
    public static string RenderItem(ShareCardModel model, ItemPicture picture)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(picture);
        const int TextLeft = 590;
        const int TextWidth = Width - Margin - TextLeft;
        const int LineTop = 350;
        const int LineHeight = 120;
        const double UnitShare = 0.5;

        var svg = Start();
        Append(svg, $"<rect width=\"{Width}\" height=\"{FootTop}\" fill=\"{ShareCardPalette.Bright(model.HueStep)}\"/><g filter=\"url(#shadow)\">");
        AppendPicture(svg, picture, 40, 34, TextLeft - 40 - 44, FootTop - 68);
        svg.Append("</g>");

        // A price that never moved draws no line, because it says nothing.
        var line = SparklineRenderer.Render(model.Closes.Distinct().Count() > 1 ? model.Closes : [], TextWidth, LineHeight);

        // The unit in words stands smaller behind the number, so that a price in the billions is still large.
        var space = model.ValueText.IndexOf(' ', StringComparison.Ordinal);
        var (number, unit) = space < 0 ? (model.ValueText, string.Empty) : (model.ValueText[..space], model.ValueText[(space + 1)..]);
        var size = Math.Min(116, (int)(TextWidth / (WidthOf(number) + (unit.Length == 0 ? 0 : (WidthOf(unit) + 0.3) * UnitShare))));
        var valueBaseline = (line.IsEmpty ? 260 : 150) + size / 3;
        var unitMarkup = unit.Length == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"<tspan font-size=\"{size * UnitShare:0.#}\" dx=\"{size * 0.16:0.#}\">{SecurityElement.Escape(unit)}</tspan>");
        Append(svg, $"<text x=\"{TextLeft}\" y=\"{valueBaseline}\" font-size=\"{size}\" font-weight=\"600\">{SecurityElement.Escape(number)}{unitMarkup}</text>");
        if (model is { ChangeText: { } change, ChangePercent: { } percent })
        {
            var baseline = valueBaseline + 78;
            var hasArrow = !change.StartsWith('0');
            if (hasArrow)
            {
                AppendArrow(svg, percent > 0m, TextLeft, baseline, 44);
            }

            AppendText(svg, TextLeft + (hasArrow ? 58 : 0), baseline, 46, 600, change.TrimStart('+', '−', '-') + " " + model.ChangeWindow);
        }

        if (!line.IsEmpty)
        {
            var last = line.PolylinePoints[(line.PolylinePoints.LastIndexOf(' ') + 1)..].Split(',');
            Append(svg, $"<g transform=\"translate({TextLeft} {LineTop})\"><polyline points=\"{line.PolylinePoints}\" fill=\"none\" stroke=\"{ShareCardPalette.BrightInk}\" stroke-width=\"7\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/><circle cx=\"{last[0]}\" cy=\"{last[1]}\" r=\"13\"/></g>");
        }

        AppendFoot(svg, model.Title, model.DateText);
        return svg.Append("</svg>").ToString();
    }

    private static StringBuilder Start()
    {
        var svg = new StringBuilder(512 * 1024);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\" fill=\"{ShareCardPalette.BrightInk}\">");
        Append(svg, $"<defs><filter id=\"shadow\" filterUnits=\"userSpaceOnUse\" x=\"0\" y=\"0\" width=\"{Width}\" height=\"{Height}\"><feDropShadow dx=\"0\" dy=\"10\" stdDeviation=\"9\" flood-color=\"#000\" flood-opacity=\"0.28\"/></filter></defs>");
        return svg;
    }

    /// <summary>The dark bar with the name, as large as it fits, and the logo.</summary>
    private static void AppendFoot(StringBuilder svg, string title, string? note)
    {
        Append(svg, $"<rect y=\"{FootTop}\" width=\"{Width}\" height=\"{FootHeight}\" fill=\"{ShareCardPalette.BrightInk}\"/>");
        Append(svg, $"<g transform=\"translate({Width - Margin - LogoSide} {FootTop + (FootHeight - LogoSide) / 2}) scale({LogoSide / 32.0:0.###})\">{Logo}</g><g fill=\"#fff\">");
        var right = Width - Margin - LogoSide - 28;
        if (note is not null)
        {
            AppendText(svg, right, FootTop + 69, 30, 500, note, "end");
            right -= 210;
        }

        var name = ShareCardSvgRenderer.InFont(title);
        var size = Math.Max(FitSize(name, right - Margin, TitleSize), 34);
        if (WidthOf(name) * size > right - Margin)
        {
            while (WidthOf(name + "…") * size > right - Margin)
            {
                name = name[..^1].TrimEnd();
            }

            name += "…";
        }

        AppendText(svg, Margin, FootTop + FootHeight / 2 + size * 9 / 25, size, 600, name);
        svg.Append("</g>");
    }

    private static void AppendCaption(StringBuilder svg, string caption, bool? hasRisen, double centre, double width)
    {
        const int ArrowRoom = 62;
        var baseline = FootTop - PanelPadding - 8;
        var size = FitSize(caption, (int)width - (hasRisen is null ? 0 : ArrowRoom), CaptionSize);
        if (hasRisen is not { } rises)
        {
            AppendText(svg, centre, baseline, size, 600, caption, "middle");
            return;
        }

        var left = centre - (ArrowRoom + WidthOf(caption) * size) / 2;
        AppendArrow(svg, rises, left, baseline, 48);
        AppendText(svg, left + ArrowRoom, baseline, size, 600, caption);
    }

    private static void AppendArrow(StringBuilder svg, bool rises, double left, double baseline, int width)
    {
        var height = width * 0.86;
        Append(svg, $"<path d=\"M{left:0.#} {(rises ? baseline : baseline - height):0.#}h{width}l{-width / 2.0:0.#} {(rises ? -height : height):0.#}z\" fill=\"{(rises ? Gain : Loss)}\"/>");
    }

    private static int FitSize(string value, int width, int largest) => Math.Min(largest, (int)(width / WidthOf(value)));

    /// <summary>The width of a text in the bold typeface as a share of its size, estimated a little too wide.</summary>
    private static double WidthOf(string value) => value.Sum(character => character switch
    {
        ' ' or '.' or ',' or '\'' or '’' or ':' or '|' or 'i' or 'j' or 'l' or 'I' => 0.3,
        'f' or 'r' or 't' or '(' or ')' or '-' or '1' => 0.42,
        'm' or 'w' or 'M' or 'W' or '%' or '…' => 0.92,
        >= 'A' and <= 'Z' => 0.72,
        >= 'a' and <= 'z' => 0.59,
        _ => 0.66,
    });

    private static void AppendPicture(StringBuilder svg, ItemPicture picture, double left, double top, double width, double height)
    {
        var scale = Math.Min(width / picture.Width, height / picture.Height);
        var (shownWidth, shownHeight) = (picture.Width * scale, picture.Height * scale);
        Append(svg, $"<image x=\"{left + (width - shownWidth) / 2:0.#}\" y=\"{top + (height - shownHeight) / 2:0.#}\" width=\"{shownWidth:0.#}\" height=\"{shownHeight:0.#}\" xlink:href=\"{picture.Address}\"/>");
    }

    private static void AppendText(StringBuilder svg, double x, double y, int size, int weight, string value, string anchor = "start") =>
        Append(svg, $"<text x=\"{x:0.#}\" y=\"{y:0.#}\" font-size=\"{size}\" font-weight=\"{weight}\" text-anchor=\"{anchor}\">{SecurityElement.Escape(value)}</text>");

    private static void Append(StringBuilder svg, FormattableString value) => svg.Append(value.ToString(CultureInfo.InvariantCulture));
}
