using System.Globalization;
using System.Security;
using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// The picture of an automatic post: real pictures of the items and as few words as possible. It holds literal sizes, because its
/// output is a picture and not a page.
/// </summary>
public static class PriceCardSvg
{
    /// <summary>The shape of a link card, so that every platform shows the whole picture.</summary>
    public const int Width = 1200;

    public const int Height = 630;

    private const int Half = Width / 2;
    private const int NameLength = 30;
    private const int GraphTop = 60;
    private const int GraphBottom = 570;
    private const string Dark = "#20140f";
    private const string Light = "#ffffff";

    /// <summary>The average width of a bold letter, as a part of the font size.</summary>
    private const double LetterWidth = 0.56;

    /// <summary>The embedded font holds the characters before this one and some punctuation.</summary>
    private const char LastLatinCharacter = '\u0100';

    public static string SideBySide(CardItem first, CardItem second, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        Append(svg, $"<rect x=\"{Half}\" width=\"{Half}\" height=\"{Height}\" fill=\"{grounds[^1]}\"/>");
        AppendHalf(svg, first, Half / 2, InkOn(grounds[0]));
        AppendHalf(svg, second, Half + Half / 2, InkOn(grounds[^1]));
        return End(svg);
    }

    /// <summary>One picture; the surprising price is the large one.</summary>
    public static string TwoStates(CardItem dearer, CardItem cheaper, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendPicture(svg, dearer.Picture, 340, Height / 2);
        AppendText(svg, 690, 150, 38, 600, ink, cheaper.Label);
        AppendText(svg, 686, 250, 104, 700, ink, cheaper.Statement);
        AppendText(svg, 690, 366, 38, 600, ink, dearer.Label);
        AppendText(svg, 682, 516, Fit(dearer.Statement, 480, 170), 700, "#c81e10", dearer.Statement);
        return End(svg);
    }

    /// <summary>One item, as large as the card allows, and its price.</summary>
    public static string OneItem(CardItem item, IReadOnlyList<string> grounds)
    {
        const int WordsCentre = 860;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendPicture(svg, item.Picture, 310, Height / 2);
        AppendText(svg, WordsCentre, 370, Fit(item.Statement, 560, 210), 700, ink, item.Statement, "middle");
        AppendText(svg, WordsCentre, 440, 38, 600, ink, item.Label, "middle");
        return End(svg);
    }

    /// <summary>Several small things with one price on the left, one thing on the right.</summary>
    public static string Basket(string name, string total, IReadOnlyList<ItemPicture> pictures, CardItem item, IReadOnlyList<string> grounds)
    {
        const int Columns = 2;
        const int CellWidth = 210;
        const int CellHeight = 165;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendText(svg, Half / 2, 84, 38, 600, ink, name, "middle");
        for (var index = 0; index < pictures.Count; index++)
        {
            AppendPicture(svg, pictures[index], Half / 2 + (index % Columns * 2 - 1) * CellWidth / 2, 190 + index / Columns * CellHeight);
        }

        AppendText(svg, Half / 2, 540, Fit(total, Half - 60, 124), 700, ink, total, "middle");
        Append(svg, $"<rect x=\"{Half}\" width=\"{Half}\" height=\"{Height}\" fill=\"{grounds[^1]}\"/>");
        AppendHalf(svg, item, Half + Half / 2, InkOn(grounds[^1]));
        return End(svg);
    }

    /// <summary>One thing on the left and all that its price buys on the right.</summary>
    public static string Heap(CardItem item, CardItem piece, int count, IReadOnlyList<string> grounds)
    {
        const int Left = 430;
        const int Margin = 24;
        const int Top = 100;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendText(svg, Left / 2, 84, 38, 600, ink, item.Label, "middle");
        AppendPicture(svg, item.Picture, Left / 2, 280);
        AppendText(svg, Left / 2, 540, Fit(item.Statement, Left - 60, 124), 700, ink, item.Statement, "middle");
        Append(svg, $"<rect x=\"{Left}\" width=\"{Width - Left}\" height=\"{Height}\" fill=\"{grounds[^1]}\"/>");
        AppendText(svg, (Left + Width) / 2, 64, 38, 600, InkOn(grounds[^1]), $"{count.ToString(CultureInfo.InvariantCulture)} × {piece.Label}", "middle");

        // The number of columns that leaves the pieces largest.
        var (width, height) = (Width - Left - 2 * Margin, Height - Top - Margin);
        var (columns, scale) = Enumerable.Range(1, count)
            .Select(columns => (columns, Scale: Math.Min((double)width / columns / piece.Picture.Width, (double)height / RowsOf(count, columns) / piece.Picture.Height)))
            .MaxBy(choice => choice.Scale);
        var small = piece.Picture with { Width = (int)(piece.Picture.Width * scale * 0.92), Height = (int)(piece.Picture.Height * scale * 0.92) };
        var (cellWidth, cellHeight) = (width / columns, height / RowsOf(count, columns));
        for (var index = 0; index < count; index++)
        {
            AppendPicture(svg, small, Left + Margin + index % columns * cellWidth + cellWidth / 2, Top + index / columns * cellHeight + cellHeight / 2);
        }

        return End(svg);
    }

    /// <summary>Three things with a number each, on one ground.</summary>
    public static string Counted(IReadOnlyList<CardItem> items, string caption, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var column = Width / items.Count;
        for (var index = 0; index < items.Count; index++)
        {
            var centre = index * column + column / 2;
            AppendPicture(svg, items[index].Picture, centre, 200);
            AppendText(svg, centre, 420, Fit(items[index].Statement, column - 40, 124), 700, ink, items[index].Statement, "middle");
            AppendText(svg, centre, 480, 38, 600, ink, items[index].Label, "middle");
        }

        AppendText(svg, Half, 585, 28, 500, ink, caption, "middle");
        return End(svg);
    }

    /// <summary>Two lines that start at the same point.</summary>
    public static string YearRace(CardItem winner, IReadOnlyList<decimal> winnerPrices, CardItem loser, IReadOnlyList<decimal> loserPrices, string period, IReadOnlyList<string> grounds)
    {
        const int GraphWidth = 610;
        const int WordsLeft = 636;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var first = Smooth(winnerPrices);
        var second = Smooth(loserPrices);
        var highest = Math.Max(first.Max(), second.Max());
        var lowest = Math.Min(first.Min(), second.Min());
        AppendLine(svg, Points(second, GraphWidth, lowest, highest, GraphTop), ink, 8, 0.55);
        AppendLine(svg, Points(first, GraphWidth, lowest, highest, GraphTop), "#ffd83d", 12, 1);
        AppendText(svg, WordsLeft, 132, 104, 700, "#ffd83d", winner.Statement);
        AppendText(svg, WordsLeft, 190, 38, 600, ink, winner.Label);
        AppendPicture(svg, winner.Picture, 1050, 140);
        AppendText(svg, WordsLeft, 540, 104, 700, ink, loser.Statement);
        AppendText(svg, WordsLeft, 596, 38, 600, ink, loser.Label);
        AppendPicture(svg, loser.Picture, 1050, 490);
        AppendText(svg, 56, 596, 28, 500, ink, period);
        return End(svg);
    }

    public static string YearChange(CardItem item, IReadOnlyList<decimal> prices, string period, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var rises = prices[^1] > prices[0];
        var line = Points(prices, Width, 0, prices.Max(), rises ? 200 : 330);
        Append(svg, $"<polygon points=\"{line}{Width},{Height} 0,{Height}\" fill=\"{ink}\" opacity=\"0.16\"/>");
        AppendLine(svg, line, ink, 9, 1);
        // The line is low where the words stand: a rise starts on the left, a fall ends on the right.
        var left = rises ? 50 : 600;
        AppendText(svg, left, 220, rises ? 220 : 190, 700, ink, item.Statement);
        AppendText(svg, left + 10, 288, 44, 700, ink, item.Label);
        AppendText(svg, left + 10, 338, 32, 500, ink, period);
        AppendPicture(svg, item.Picture, rises ? 740 : 330, rises ? 215 : 180);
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

    private static void AppendHalf(StringBuilder svg, CardItem item, int centre, string ink)
    {
        AppendText(svg, centre, 84, 38, 600, ink, item.Label, "middle");
        AppendPicture(svg, item.Picture, centre, 268);
        AppendText(svg, centre, 540, Fit(item.Statement, Half - 60, 124), 700, ink, item.Statement, "middle");
    }

    private static StringBuilder Start(string ground)
    {
        var svg = new StringBuilder(8192);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\">");
        Append(svg, $"<rect width=\"{Width}\" height=\"{Height}\" fill=\"{ground}\"/>");
        return svg;
    }

    private static string End(StringBuilder svg) => svg.Append("</svg>").ToString();

    /// <summary>The average of two weeks around each day against the first day; the first and last day stay exact.</summary>
    private static List<double> Smooth(IReadOnlyList<decimal> prices)
    {
        const int Side = 7;
        var start = (double)prices[0];
        return [.. Enumerable.Range(0, prices.Count).Where(day => day % Side == 0 || day == prices.Count - 1).Select(day =>
            day == 0 || day == prices.Count - 1
                ? (double)prices[day] / start
                : prices.Skip(Math.Max(0, day - Side)).Take(2 * Side + 1).Average(price => (double)price) / start)];
    }

    private static string Points(IReadOnlyList<decimal> values, int width, decimal lowest, decimal highest, int top) =>
        Points([.. values.Select(value => (double)value)], width, (double)lowest, (double)highest, top);

    private static string Points(List<double> values, int width, double lowest, double highest, int top)
    {
        var points = new StringBuilder();
        for (var index = 0; index < values.Count; index++)
        {
            Append(points, $"{(double)width * index / (values.Count - 1):0.#},{GraphBottom - (values[index] - lowest) / (highest - lowest) * (GraphBottom - top):0.#} ");
        }

        return points.ToString();
    }

    private static void AppendLine(StringBuilder svg, string points, string colour, int width, double opacity) =>
        Append(svg, $"<polyline points=\"{points}\" fill=\"none\" stroke=\"{colour}\" stroke-width=\"{width}\" stroke-linejoin=\"round\" stroke-linecap=\"round\" opacity=\"{opacity}\"/>");

    private static void AppendPicture(StringBuilder svg, ItemPicture picture, int centre, int middle) =>
        Append(svg, $"<image xlink:href=\"{picture.Address}\" x=\"{centre - picture.Width / 2}\" y=\"{middle - picture.Height / 2}\" width=\"{picture.Width}\" height=\"{picture.Height}\"/>");

    private static int RowsOf(int count, int columns) => (count + columns - 1) / columns;

    private static int Fit(string text, int width, int largest) => (int)Math.Min(largest, width / (LetterWidth * Math.Max(1, text.Length)));

    /// <summary>White words on a dark ground.</summary>
    private static string InkOn(string ground)
    {
        var value = int.Parse(ground.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return 0.3 * (value >> 16) + 0.59 * ((value >> 8) & 255) + 0.11 * (value & 255) < 128 ? Light : Dark;
    }

    private static bool IsInFont(char character) => character is >= ' ' and < LastLatinCharacter or '™' or '’' or '–' or '−' or '…';

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string colour, string text, string anchor = "start") =>
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" fill=\"{colour}\" text-anchor=\"{anchor}\">{SecurityElement.Escape(text)}</text>");

    private static void Append(StringBuilder text, FormattableString value) => text.Append(value.ToString(CultureInfo.InvariantCulture));
}

/// <param name="Label">The words above the statement.</param>
/// <param name="Statement">The price or the change.</param>
/// <param name="Picture">The real picture of exactly this item.</param>
public sealed record CardItem(string Label, string Statement, ItemPicture Picture);
