using System.Globalization;
using System.Security;
using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// The pictures of the automatic posts, in the look of the share cards of the site. It holds literal sizes and colours,
/// because its output is a picture and not a page. No picture shows a game's own art.
/// </summary>
public static class PriceCardSvg
{
    public const int Width = 1200;
    public const int Height = 675;

    private const int Margin = 64;
    private const int ColumnGap = 56;
    private const int RowTop = 268;
    private const int RowHeight = 116;
    private const int GraphTop = 380;
    private const int GraphBottom = 560;
    private const int MovesNameLength = 32;
    private const int ItemNameLength = 40;
    private const string Ink = "#f5f5f7";
    private const string Muted = "#b4b4ba";
    private const string Gain = "#30d158";
    private const string Loss = "#ff6961";

    /// <summary>The embedded font holds the characters before this one and some punctuation.</summary>
    private const char LastLatinCharacter = '\u0100';

    /// <summary>The rises on the left and the falls on the right.</summary>
    public static string RenderMoves(PriceCardFrame frame, string title, IReadOnlyList<PriceCardRow> rises, IReadOnlyList<PriceCardRow> falls)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(rises);
        ArgumentNullException.ThrowIfNull(falls);
        var svg = Start(frame);
        AppendText(svg, Margin, 184, 58, 600, Ink, title);
        var columnWidth = (Width - 2 * Margin - ColumnGap) / 2;
        AppendColumn(svg, rises, Margin, columnWidth);
        AppendColumn(svg, falls, Margin + columnWidth + ColumnGap, columnWidth);
        return End(svg, frame);
    }

    /// <summary>One item: its name, the change in large figures, the price and the graph from edge to edge.</summary>
    public static string RenderItem(PriceCardFrame frame, string itemName, string priceText, PriceCardChange change, string graphNote, IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(closes);
        var svg = Start(frame);
        AppendGraph(svg, frame, closes);
        AppendText(svg, Margin, 172, 48, 600, Ink, Shorten(itemName, ItemNameLength));
        AppendText(svg, Margin, 290, 108, 600, Ink, priceText);
        AppendChange(svg, Margin, 346, 38, change);
        AppendText(svg, Width - Margin, 346, 24, 500, Muted, graphNote, alignRight: true);
        return End(svg, frame);
    }

    private static void AppendColumn(StringBuilder svg, IReadOnlyList<PriceCardRow> rows, int left, int width)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            var top = RowTop + index * RowHeight;
            Append(svg, $"<rect x=\"{left}\" y=\"{top - 38}\" width=\"{width}\" height=\"1\" fill=\"{Ink}\" fill-opacity=\"0.18\"/>");
            AppendText(svg, left, top, 25, 500, Ink, Shorten(rows[index].ItemName, MovesNameLength));
            AppendChange(svg, left, top + 50, 42, rows[index].Change);
            AppendText(svg, left + width, top + 50, 28, 500, Muted, rows[index].PriceText, alignRight: true);
        }
    }

    /// <summary>The arrow says the direction to readers who cannot tell the colours apart.</summary>
    private static void AppendChange(StringBuilder svg, int left, int baseline, int size, PriceCardChange change)
    {
        var arrowWidth = size * 0.66;
        var arrowTop = baseline - size * 0.68;
        var path = change.Rises
            ? string.Create(CultureInfo.InvariantCulture, $"M{left} {baseline - 1}h{arrowWidth}L{left + arrowWidth / 2} {arrowTop}z")
            : string.Create(CultureInfo.InvariantCulture, $"M{left} {arrowTop}h{arrowWidth}L{left + arrowWidth / 2} {baseline - 1}z");
        var colour = change.Rises ? Gain : Loss;
        Append(svg, $"<path d=\"{path}\" fill=\"{colour}\"/>");
        AppendText(svg, (int)(left + arrowWidth + size * 0.3), baseline, size, 600, colour, change.Text);
    }

    private static void AppendGraph(StringBuilder svg, PriceCardFrame frame, IReadOnlyList<decimal> closes)
    {
        var lowest = closes.Min();
        var range = closes.Max() - lowest;
        var points = new StringBuilder();
        for (var index = 0; index < closes.Count; index++)
        {
            var height = range == 0 ? (GraphTop + GraphBottom) / 2d : GraphBottom - (double)((closes[index] - lowest) / range) * (GraphBottom - GraphTop);
            Append(points, $"{(double)Width * index / (closes.Count - 1):0.#},{height:0.#} ");
        }

        Append(svg, $"<polygon points=\"{points}{Width},{Height} 0,{Height}\" fill=\"{frame.GroundColour}\"/>");
        Append(svg, $"<polyline points=\"{points}\" fill=\"none\" stroke=\"{Ink}\" stroke-width=\"5\" stroke-linejoin=\"round\"/>");
    }

    private static StringBuilder Start(PriceCardFrame frame)
    {
        var svg = new StringBuilder(8192);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\">");
        Append(svg, $"<rect width=\"{Width}\" height=\"{Height}\" fill=\"{frame.StageColour}\"/>");
        AppendText(svg, Margin, 88, 30, 600, Ink, frame.GameName);
        AppendText(svg, Width - Margin, 88, 26, 500, Muted, frame.DateText, alignRight: true);
        return svg;
    }

    private static string End(StringBuilder svg, PriceCardFrame frame)
    {
        AppendText(svg, Margin, 632, 26, 600, Ink, "virtualeconomyindex.com");
        AppendText(svg, Width - Margin, 632, 24, 500, Muted, frame.SourceNote, alignRight: true);
        return svg.Append("</svg>").ToString();
    }

    /// <summary>Leaves out characters the font lacks, such as the star of knives, and cuts a long name at a space.</summary>
    internal static string Shorten(string name, int maximumLength)
    {
        var text = string.Join(' ', string.Concat(name.Where(IsInFont)).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= maximumLength)
        {
            return text;
        }

        var space = text.LastIndexOf(' ', maximumLength - 1);
        return text[..(space > maximumLength / 2 ? space : maximumLength - 1)].TrimEnd(' ', '|', '(', ',') + "…";
    }

    private static bool IsInFont(char character) => character is >= ' ' and < LastLatinCharacter or '™' or '’' or '–' or '−' or '…';

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string colour, string text, bool alignRight = false)
    {
        var anchor = alignRight ? " text-anchor=\"end\"" : string.Empty;
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" fill=\"{colour}\"{anchor}>{SecurityElement.Escape(text)}</text>");
    }

    private static void Append(StringBuilder text, FormattableString value) => text.Append(value.ToString(CultureInfo.InvariantCulture));
}
