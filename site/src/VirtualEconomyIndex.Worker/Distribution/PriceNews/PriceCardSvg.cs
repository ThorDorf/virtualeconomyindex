using System.Globalization;
using System.Security;
using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// The pictures of the automatic posts: one large statement, one drawing and as few words as possible, so that they are read
/// while scrolling. It holds literal sizes, because its output is a picture and not a page. No picture shows a game's own art.
/// </summary>
public static class PriceCardSvg
{
    public const int Size = 1200;

    /// <summary>More things than this cannot be counted at a glance.</summary>
    public const int MaximumCopies = 12;

    private const int Margin = 70;
    private const int Inner = Size - 2 * Margin;
    private const int GraphTop = 650;
    private const int FooterLine = 1138;
    private const int NameLength = 34;
    private const string Site = "virtualeconomyindex.com";

    /// <summary>The average width of a bold letter, as a part of the font size.</summary>
    private const double LetterWidth = 0.57;

    /// <summary>The embedded font holds the characters before this one and some punctuation.</summary>
    private const char LastLatinCharacter = '\u0100';

    /// <summary>What happened to one price: the statement, the thing and the line of its price.</summary>
    public static string RenderStory(string statement, string explanation, string priceText, string gameName, string? picture, PriceCardColours colours, IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(statement);
        ArgumentNullException.ThrowIfNull(colours);
        ArgumentNullException.ThrowIfNull(closes);
        var svg = Start(colours.Paper);
        var size = Fit(statement, Inner, 290);
        var statementLine = Margin + (int)(size * 0.78);
        var explanationLine = statementLine + 84;
        AppendGraph(svg, colours, closes, picture is null ? explanationLine + 130 : GraphTop);
        AppendText(svg, Margin - size / 24, statementLine, size, 700, colours.Ink, statement);
        AppendText(svg, Margin, explanationLine, Fit(explanation, Inner, 50), 600, colours.Quiet, explanation);
        if (picture is not null)
        {
            var top = explanationLine + 20;
            var side = Math.Min(620, 990 - top);
            AppendPicture(svg, picture, (Size - side) / 2, top, side);
        }

        AppendText(svg, Margin, FooterLine, 46, 700, colours.Ink, priceText);
        AppendText(svg, Size - Margin, FooterLine - 38, 28, 700, colours.Ink, gameName, "end");
        AppendText(svg, Size - Margin, FooterLine, 28, 500, colours.Ink, Site, "end");
        return End(svg);
    }

    /// <summary>Two things and a question. The answer stands on its head, as in a magazine.</summary>
    public static string RenderQuestion(string question, string gameName, PriceCardSide left, PriceCardSide right, string answer)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        const int half = Size / 2;
        var svg = Start(left.Colours.Paper);
        Append(svg, $"<rect x=\"{half}\" width=\"{half}\" height=\"{Size}\" fill=\"{(right.Colours == left.Colours ? right.Colours.Ground : right.Colours.Paper)}\"/>");
        AppendText(svg, half, 190, 108, 700, "#1b1b1f", question, "middle");
        AppendSide(svg, left, 0);
        AppendSide(svg, right, half);
        Append(svg, $"<g transform=\"rotate(180 {half} 1030)\">");
        AppendText(svg, half, 1040, Fit(answer, Inner, 30), 500, "#1b1b1f", answer, "middle");
        svg.Append("</g>");
        AppendText(svg, half, FooterLine, 28, 600, "#1b1b1f", $"{gameName} · {Site}", "middle");
        return End(svg);
    }

    /// <summary>What one thing is worth in another thing, drawn as many times as it fits into the price.</summary>
    public static string RenderSwap(string statement, string result, string gameName, string dearPicture, string picture, PriceCardColours colours, int copies)
    {
        ArgumentNullException.ThrowIfNull(colours);
        ArgumentOutOfRangeException.ThrowIfLessThan(copies, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(copies, MaximumCopies);
        const int top = 570;
        const int height = 400;
        const int dear = 370;
        var svg = Start(colours.Paper);
        AppendText(svg, Size / 2, 170, Fit(statement, Inner, 92), 700, colours.Ink, statement, "middle");
        AppendPicture(svg, dearPicture, (Size - dear) / 2, 195, dear);
        var columns = Enumerable.Range(1, copies).MaxBy(count => CellOf(count, copies, height));
        var rows = (copies + columns - 1) / columns;
        var cell = CellOf(columns, copies, height);
        for (var index = 0; index < copies; index++)
        {
            var row = index / columns;
            var inRow = Math.Min(columns, copies - row * columns);
            var left = (Size - inRow * cell) / 2 + index % columns * cell;
            var above = top + (height - rows * cell) / 2 + row * cell;

            // Each lies a little differently, as in a heap.
            Append(svg, $"<g transform=\"rotate({index * 7 % 5 * 7 - 14} {left + cell / 2} {above + cell / 2})\">");
            AppendPicture(svg, picture, left, above, cell);
            svg.Append("</g>");
        }

        AppendText(svg, Size / 2, 1055, Fit(result, Inner, 76), 700, colours.Ink, result, "middle");
        AppendText(svg, Size / 2, FooterLine, 28, 600, colours.Quiet, $"{gameName} · {Site}", "middle");
        return End(svg);
    }

    /// <summary>Leaves out characters the font lacks, such as the star of knives, and cuts a long name at a space.</summary>
    internal static string Shorten(string name)
    {
        var text = string.Join(' ', string.Concat(name.Where(IsInFont)).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= NameLength)
        {
            return text;
        }

        var space = text.LastIndexOf(' ', NameLength - 1);
        return text[..(space > NameLength / 2 ? space : NameLength - 1)].TrimEnd(' ', '|', '(', ',') + "…";
    }

    private static void AppendSide(StringBuilder svg, PriceCardSide side, int left)
    {
        const int width = Size / 2;
        AppendPicture(svg, side.Picture, left + 60, 320, width - 120);
        var name = Shorten(side.ItemName);
        AppendText(svg, left + width / 2, 920, Fit(name, width - 60, 56), 700, side.Colours.Ink, name, "middle");
    }

    private static int CellOf(int columns, int copies, int height) => Math.Min(Inner / columns, height / ((copies + columns - 1) / columns));

    private static int Fit(string text, int width, int largest) => (int)Math.Min(largest, width / (LetterWidth * Math.Max(1, text.Length)));

    private static void AppendGraph(StringBuilder svg, PriceCardColours colours, IReadOnlyList<decimal> closes, int top)
    {
        // The bottom of the picture is zero, so that half the price is half the height.
        var highest = closes.Max();
        var points = new StringBuilder();
        for (var index = 0; index < closes.Count; index++)
        {
            var height = Size - (double)(closes[index] / highest) * (Size - top);
            Append(points, $"{(double)Size * index / (closes.Count - 1):0.#},{height:0.#} ");
        }

        Append(svg, $"<polygon points=\"{points}{Size},{Size} 0,{Size}\" fill=\"{colours.Ground}\"/>");
        Append(svg, $"<polyline points=\"{points}\" fill=\"none\" stroke=\"{colours.Quiet}\" stroke-width=\"8\" stroke-linejoin=\"round\"/>");
    }

    private static StringBuilder Start(string paper)
    {
        var svg = new StringBuilder(8192);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{Size}\" height=\"{Size}\" viewBox=\"0 0 {Size} {Size}\" font-family=\"Inter\">");
        Append(svg, $"<rect width=\"{Size}\" height=\"{Size}\" fill=\"{paper}\"/>");
        return svg;
    }

    private static string End(StringBuilder svg) => svg.Append("</svg>").ToString();

    private static bool IsInFont(char character) => character is >= ' ' and < LastLatinCharacter or '™' or '’' or '–' or '−' or '…';

    private static void AppendPicture(StringBuilder svg, string picture, int left, int top, int side) =>
        Append(svg, $"<image xlink:href=\"{picture}\" x=\"{left}\" y=\"{top}\" width=\"{side}\" height=\"{side}\"/>");

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string colour, string text, string anchor = "start") =>
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" fill=\"{colour}\" text-anchor=\"{anchor}\">{SecurityElement.Escape(text)}</text>");

    private static void Append(StringBuilder text, FormattableString value) => text.Append(value.ToString(CultureInfo.InvariantCulture));
}
