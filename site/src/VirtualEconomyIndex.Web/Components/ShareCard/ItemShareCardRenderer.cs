using System.Globalization;
using System.Security;
using System.Text;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Components.ShareCard;

/// <summary>The picture of an item as its source gave it.</summary>
public sealed record ShareCardPicture(byte[] File, bool IsPixelArt);

/// <summary>A share card before it is drawn: the document and the pictures over it.</summary>
public sealed record ShareCardDrawing(string Svg, IReadOnlyList<RasterPicture> Pictures);

/// <summary>One item of <see cref="ItemShareCardRenderer.RenderPage"/>.</summary>
/// <param name="Picture">Its picture.</param>
/// <param name="Caption">The price or the change; null leaves it out.</param>
/// <param name="HasRisen">The arrow before the caption; null draws none.</param>
/// <param name="HueStep">The colour of its panel.</param>
public sealed record ShareCardPanel(ShareCardPicture Picture, string? Caption, bool? HasRisen, int HueStep);

/// <summary>
/// The share cards with item pictures, in the look of the playable games: each item large on one flat bright colour. They are seen
/// about 350 pixels wide between other messages, so nothing is smaller than a tenth of the height except the date.
/// Sizes and colours are literal, because the output is a picture and not a page.
/// </summary>
public static class ItemShareCardRenderer
{
    /// <summary>A unit in words stands smaller behind its number, so that a price in the billions is still large.</summary>
    private const double UnitShare = 0.56;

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
    public static ShareCardDrawing RenderPage(string title, IReadOnlyList<ShareCardPanel> panels)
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
        var pictures = new List<RasterPicture>(panels.Count);
        for (var index = 0; index < panels.Count; index++)
        {
            pictures.Add(Place(panels[index].Picture, index * panelWidth + PanelPadding, PanelPadding, panelWidth - 2 * PanelPadding, FootTop - 2 * PanelPadding - captionRoom));
        }

        for (var index = 0; index < panels.Count; index++)
        {
            if (panels[index].Caption is { } caption)
            {
                AppendCaption(svg, caption, panels[index].HasRisen, (index + 0.5) * panelWidth, panelWidth - 2 * PanelPadding);
            }
        }

        AppendFoot(svg, title, null);
        return new ShareCardDrawing(svg.Append("</svg>").ToString(), pictures);
    }

    /// <summary>One item: its picture on the left, the name, the price, the change and the line of the price on the right.</summary>
    public static ShareCardDrawing RenderItem(ShareCardModel model, ShareCardPicture picture)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(picture);
        const int TextLeft = 590;
        const int TextWidth = Width - Margin - TextLeft;
        const int LineTop = 350;
        const int LineHeight = 120;

        var svg = Start();
        Append(svg, $"<rect width=\"{Width}\" height=\"{FootTop}\" fill=\"{ShareCardPalette.Bright(model.HueStep)}\"/>");

        // A price that never moved draws no line, because it says nothing.
        var line = SparklineRenderer.Render(model.Closes.Distinct().Count() > 1 ? model.Closes : [], TextWidth, LineHeight);

        var size = FitPrice(model.ValueText, TextWidth, 116);
        var valueBaseline = (line.IsEmpty ? 260 : 150) + size / 3;
        AppendPrice(svg, TextLeft, valueBaseline, size, model.ValueText);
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
        return new ShareCardDrawing(svg.Append("</svg>").ToString(), [Place(picture, 40, 34, TextLeft - 40 - 44, FootTop - 68)]);
    }

    private static StringBuilder Start()
    {
        var svg = new StringBuilder(8192);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\" fill=\"{ShareCardPalette.BrightInk}\">");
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
            AppendText(svg, right, FootTop + 69, 30, 500, note, isRightAligned: true);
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
        var arrowRoom = hasRisen is null ? 0 : ArrowRoom;
        var size = FitPrice(caption, (int)width - arrowRoom, CaptionSize);
        var left = centre - (arrowRoom + PriceWidthOf(caption) * size) / 2;
        if (hasRisen is { } rises)
        {
            AppendArrow(svg, rises, left, baseline, 48);
        }

        AppendPrice(svg, left + arrowRoom, baseline, size, caption);
    }

    /// <summary>A price: the number, and behind it a unit such as "exalted" smaller.</summary>
    private static void AppendPrice(StringBuilder svg, double left, double baseline, int size, string value)
    {
        var (number, unit) = SplitPrice(value);
        AppendText(svg, left, baseline, size, 600, number, unit.Length == 0 ? string.Empty : string.Create(
            CultureInfo.InvariantCulture, $"<tspan font-size=\"{size * UnitShare:0.#}\" dx=\"{size * 0.18:0.#}\">{SecurityElement.Escape(unit)}</tspan>"));
    }

    private static (string Number, string Unit) SplitPrice(string value) =>
        value.IndexOf(' ', StringComparison.Ordinal) is var space and > 0 ? (value[..space], value[(space + 1)..]) : (value, string.Empty);

    private static double PriceWidthOf(string value)
    {
        var (number, unit) = SplitPrice(value);
        return WidthOf(number) + (unit.Length == 0 ? 0 : WidthOf(unit) * UnitShare + 0.18);
    }

    private static int FitPrice(string value, int width, int largest) => Math.Min(largest, (int)(width / PriceWidthOf(value)));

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

    private static RasterPicture Place(ShareCardPicture picture, double left, double top, double width, double height) =>
        new(picture.File, left, top, width, height, picture.IsPixelArt);

    /// <param name="svg">The document.</param>
    /// <param name="x">Where the text starts, or ends with <paramref name="isRightAligned"/>.</param>
    /// <param name="y">The line it stands on.</param>
    /// <param name="size">The size of the letters.</param>
    /// <param name="weight">Their weight.</param>
    /// <param name="value">The text.</param>
    /// <param name="ending">Markup behind the text, inside the same element.</param>
    /// <param name="isRightAligned">Whether it ends at <paramref name="x"/>.</param>
    private static void AppendText(StringBuilder svg, double x, double y, int size, int weight, string value, string ending = "", bool isRightAligned = false) =>
        Append(svg, $"<text x=\"{x:0.#}\" y=\"{y:0.#}\" font-size=\"{size}\" font-weight=\"{weight}\" text-anchor=\"{(isRightAligned ? "end" : "start")}\">{SecurityElement.Escape(value)}{ending}</text>");

    private static void Append(StringBuilder svg, FormattableString value) => svg.Append(value.ToString(CultureInfo.InvariantCulture));
}
