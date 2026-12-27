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
    /// <summary>A square stands twice as tall in the feed of a phone as a wide picture.</summary>
    public const int Width = 1200;

    public const int Height = 1200;

    /// <summary>How many times larger pixel art may become: the pixels are meant to be seen, as in the game.</summary>
    public const int LargestPixelStep = 7;

    /// <summary>A description of at most this many letters stands larger.</summary>
    private const int ShortQuote = 32;

    private const int Half = Width / 2;
    private const int NameLength = 34;
    private const int GraphBottom = 1090;

    /// <summary>Every card with a price keeps it, and the name above it, on the same lines.</summary>
    private const int NameLine = 1000;
    private const int PriceLine = 1130;
    private const int NameSize = 48;
    private const int PriceSize = 136;
    private const int HalfPictureMiddle = 480;
    private const string WinnerColour = "#ffd83d";
    private const string Dark = "#20140f";
    private const string Light = "#ffffff";

    /// <summary>The average width of a bold letter, as a part of the font size.</summary>
    private const double LetterWidth = 0.56;

    /// <summary>The embedded font holds the characters before this one and some punctuation.</summary>
    private const char LastLatinCharacter = '\u0100';

    public static string SideBySide(CardItem first, CardItem second, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        AppendRightGround(svg, grounds);
        AppendHalf(svg, first, Half / 2, InkOn(grounds[0]));
        AppendHalf(svg, second, Half + Half / 2, InkOn(grounds[^1]));
        return End(svg);
    }

    /// <summary>One picture; the surprising price is the large one.</summary>
    public static string TwoStates(CardItem dearer, CardItem cheaper, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendPicture(svg, dearer.Picture, Half, 340, 1000, 560);
        AppendText(svg, Half / 2, NameLine, NameSize, 600, ink, cheaper.Label, "middle");
        AppendText(svg, Half / 2, PriceLine, Fit(cheaper.Statement, Half - 60, PriceSize), 700, ink, cheaper.Statement, "middle");
        AppendText(svg, Half + Half / 2, NameLine, NameSize, 600, ink, dearer.Label, "middle");
        AppendText(svg, Half + Half / 2, PriceLine, Fit(dearer.Statement, Half - 60, PriceSize), 700, "#c81e10", dearer.Statement, "middle");
        return End(svg);
    }

    /// <summary>One item, as large as the card allows, and its price.</summary>
    public static string OneItem(CardItem item, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendPicture(svg, item.Picture, Half, 420, 1000, 660);
        AppendText(svg, Half, 860, NameSize, 600, ink, item.Label, "middle");
        AppendText(svg, Half, 1080, Fit(item.Statement, Width - 120, 240), 700, ink, item.Statement, "middle");
        return End(svg);
    }

    /// <summary>What the game says about the item, between its picture and its price.</summary>
    public static string Quote(CardItem item, string quote, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        AppendQuote(svg, item, quote, Half, Width, quote.Length > ShortQuote ? 74 : 96, InkOn(grounds[0]));
        return End(svg);
    }

    public static string TwoQuotes(CardItem first, string firstQuote, CardItem second, string secondQuote, IReadOnlyList<string> grounds)
    {
        const int Size = 56;
        var svg = Start(grounds[0]);
        AppendRightGround(svg, grounds);
        AppendQuote(svg, first, firstQuote, Half / 2, Half, Size, InkOn(grounds[0]));
        AppendQuote(svg, second, secondQuote, Half + Half / 2, Half, Size, InkOn(grounds[^1]));
        return End(svg);
    }

    /// <summary>Several small things with one price on the left, one thing on the right.</summary>
    public static string Basket(string name, string total, IReadOnlyList<ItemPicture> pictures, CardItem item, IReadOnlyList<string> grounds)
    {
        const int Columns = 2;
        const int Cell = 270;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var rows = RowsOf(pictures.Count, Columns);
        for (var index = 0; index < pictures.Count; index++)
        {
            AppendPicture(svg, pictures[index], Half / 2 + (index % Columns * 2 - 1) * Cell / 2, HalfPictureMiddle + (index / Columns * 2 - rows + 1) * Cell / 2, Cell - 30, Cell - 30);
        }

        AppendText(svg, Half / 2, NameLine, NameSize, 600, ink, name, "middle");
        AppendText(svg, Half / 2, PriceLine, Fit(total, Half - 60, PriceSize), 700, ink, total, "middle");
        AppendRightGround(svg, grounds);
        AppendHalf(svg, item, Half + Half / 2, InkOn(grounds[^1]));
        return End(svg);
    }

    /// <summary>One thing at the top and all that its price buys below.</summary>
    public static string Heap(CardItem item, CardItem piece, int count, IReadOnlyList<string> grounds)
    {
        const int Top = 420;
        const int Margin = 30;
        const int PiecesTop = Top + 110;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        AppendPicture(svg, item.Picture, 310, Top / 2, 520, 350);
        AppendText(svg, 880, 160, NameSize, 600, ink, item.Label, "middle");
        AppendText(svg, 880, 310, Fit(item.Statement, 560, PriceSize), 700, ink, item.Statement, "middle");
        Append(svg, $"<rect y=\"{Top}\" width=\"{Width}\" height=\"{Height - Top}\" fill=\"{grounds[^1]}\"/>");
        AppendText(svg, Half, Top + 76, NameSize, 600, InkOn(grounds[^1]), $"{count.ToString(CultureInfo.InvariantCulture)} × {piece.Label}", "middle");

        // The number of columns that leaves the pieces largest.
        var (width, height) = (Width - 2 * Margin, Height - PiecesTop - Margin);
        var columns = Enumerable.Range(1, count)
            .MaxBy(columns => Math.Min((double)width / columns / piece.Picture.Width, (double)height / RowsOf(count, columns) / piece.Picture.Height));
        var (cellWidth, cellHeight) = (width / columns, height / RowsOf(count, columns));
        for (var index = 0; index < count; index++)
        {
            AppendPicture(svg, piece.Picture, Margin + index % columns * cellWidth + cellWidth / 2, PiecesTop + index / columns * cellHeight + cellHeight / 2, cellWidth * 0.92, cellHeight * 0.92);
        }

        return End(svg);
    }

    /// <summary>Some things below each other with a number each, on one ground.</summary>
    public static string Counted(IReadOnlyList<CardItem> items, string caption, IReadOnlyList<string> grounds)
    {
        const int Bottom = 1090;
        const int Words = 430;
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var row = Bottom / items.Count;
        for (var index = 0; index < items.Count; index++)
        {
            var middle = index * row + row / 2 + 20;
            AppendPicture(svg, items[index].Picture, 230, middle, 300, row - 70);
            AppendText(svg, Words, middle + 20, Fit(items[index].Statement, Width - Words - 50, 150), 700, ink, items[index].Statement);
            AppendText(svg, Words + 6, middle + 86, NameSize, 600, ink, items[index].Label);
        }

        AppendText(svg, Half, 1150, 38, 500, ink, caption, "middle");
        return End(svg);
    }

    /// <summary>Two lines that start at the same point, below the two things they are about.</summary>
    public static string YearRace(CardItem winner, IReadOnlyList<decimal> winnerPrices, CardItem loser, IReadOnlyList<decimal> loserPrices, string period, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var first = Smooth(winnerPrices);
        var second = Smooth(loserPrices);
        var highest = Math.Max(first.Max(), second.Max());
        var lowest = Math.Min(first.Min(), second.Min());
        AppendLine(svg, Points(second, lowest, highest, 730), ink, 10, 0.85);
        AppendLine(svg, Points(first, lowest, highest, 730), WinnerColour, 16, 1);
        AppendRacer(svg, winner, Half / 2, WinnerColour);
        AppendRacer(svg, loser, Half + Half / 2, ink);
        AppendText(svg, Half, 660, NameSize, 600, ink, period, "middle");
        return End(svg);
    }

    public static string YearChange(CardItem item, IReadOnlyList<decimal> prices, string period, IReadOnlyList<string> grounds)
    {
        var svg = Start(grounds[0]);
        var ink = InkOn(grounds[0]);
        var line = Points([.. prices.Select(price => (double)price)], 0, (double)prices.Max(), 620);
        Append(svg, $"<polygon points=\"{line}{Width},{Height} 0,{Height}\" fill=\"{ink}\" opacity=\"0.16\"/>");
        AppendLine(svg, line, ink, 12, 1);
        AppendPicture(svg, item.Picture, Half / 2, 290, Half - 80, 440);
        AppendText(svg, Half + Half / 2 - 20, 300, Fit(item.Statement, Half - 40, 230), 700, ink, item.Statement, "middle");
        AppendText(svg, Half + Half / 2 - 20, 385, Fit(item.Label, Half - 40, NameSize), 600, ink, item.Label, "middle");
        AppendText(svg, Half + Half / 2 - 20, 445, 42, 500, ink, period, "middle");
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
        AppendPicture(svg, item.Picture, centre, HalfPictureMiddle, Half - 60, 640);
        AppendNameAndPrice(svg, item, centre, Half, ink);
    }

    private static void AppendRacer(StringBuilder svg, CardItem item, int centre, string ink)
    {
        AppendPicture(svg, item.Picture, centre, 210, Half - 100, 300);
        AppendText(svg, centre, 440, Fit(item.Label, Half - 40, NameSize), 600, ink, item.Label, "middle");
        AppendText(svg, centre, 575, PriceSize, 700, ink, item.Statement, "middle");
    }

    private static void AppendQuote(StringBuilder svg, CardItem item, string quote, int centre, int width, int size, string ink)
    {
        const int PictureMiddle = 325;
        const int QuoteMiddle = 755;
        var lines = Wrap($"“{quote}”", (int)((width - 100) / (LetterWidth * size)));
        var lineHeight = size * 5 / 4;
        AppendPicture(svg, item.Picture, centre, PictureMiddle, width - 80, 540);
        for (var index = 0; index < lines.Count; index++)
        {
            AppendText(svg, centre, QuoteMiddle + size / 3 - (lines.Count - 1) * lineHeight / 2 + index * lineHeight, size, 700, ink, lines[index], "middle");
        }

        AppendNameAndPrice(svg, item, centre, width, ink);
    }

    private static void AppendNameAndPrice(StringBuilder svg, CardItem item, int centre, int width, string ink)
    {
        AppendText(svg, centre, NameLine, Fit(item.Label, width - 40, NameSize), 600, ink, item.Label, "middle");
        AppendText(svg, centre, PriceLine, Fit(item.Statement, width - 60, PriceSize), 700, ink, item.Statement, "middle");
    }

    private static void AppendRightGround(StringBuilder svg, IReadOnlyList<string> grounds) =>
        Append(svg, $"<rect x=\"{Half}\" width=\"{Half}\" height=\"{Height}\" fill=\"{grounds[^1]}\"/>");

    /// <summary>Lines of about equal length, none longer than the given number of letters.</summary>
    internal static List<string> Wrap(string text, int letters)
    {
        var count = (int)Math.Ceiling((double)text.Length / letters);
        while (true)
        {
            var wanted = Math.Min(letters, (double)text.Length / count);
            List<string> lines = [string.Empty];
            foreach (var word in text.Split(' '))
            {
                var line = lines[^1];
                var longer = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length == 0 || (longer.Length <= letters && (lines.Count == count || line.Length + word.Length / 2.0 < wanted)))
                {
                    lines[^1] = longer;
                }
                else
                {
                    lines.Add(word);
                }
            }

            if (lines.Count <= count || count > text.Length)
            {
                return lines;
            }

            count++;
        }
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

    private static string Points(List<double> values, double lowest, double highest, int top)
    {
        var points = new StringBuilder();
        for (var index = 0; index < values.Count; index++)
        {
            Append(points, $"{(double)Width * index / (values.Count - 1):0.#},{GraphBottom - (values[index] - lowest) / (highest - lowest) * (GraphBottom - top):0.#} ");
        }

        return points.ToString();
    }

    private static void AppendLine(StringBuilder svg, string points, string colour, int width, double opacity) =>
        Append(svg, $"<polyline points=\"{points}\" fill=\"none\" stroke=\"{colour}\" stroke-width=\"{width}\" stroke-linejoin=\"round\" stroke-linecap=\"round\" opacity=\"{opacity}\"/>");

    /// <summary>A picture that is larger than its place is made smaller; pixel art arrives small enough.</summary>
    private static void AppendPicture(StringBuilder svg, ItemPicture picture, int centre, int middle, double largestWidth, double largestHeight)
    {
        var scale = Math.Min(1, Math.Min(largestWidth / picture.Width, largestHeight / picture.Height));
        var (width, height) = ((int)(picture.Width * scale), (int)(picture.Height * scale));
        Append(svg, $"<image xlink:href=\"{picture.Address}\" x=\"{centre - width / 2}\" y=\"{middle - height / 2}\" width=\"{width}\" height=\"{height}\"/>");
    }

    private static int RowsOf(int count, int columns) => (count + columns - 1) / columns;

    private static int Fit(string text, int width, int largest) => (int)Math.Min(largest, width / (LetterWidth * Math.Max(1, text.Length)));

    /// <summary>White words on a dark ground.</summary>
    private static string InkOn(string ground)
    {
        var value = int.Parse(ground.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return 0.3 * (value >> 16) + 0.59 * ((value >> 8) & 255) + 0.11 * (value & 255) < 128 ? Light : Dark;
    }

    private static bool IsInFont(char character) => character is >= ' ' and < LastLatinCharacter or '™' or '’' or '“' or '”' or '–' or '−' or '…';

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string colour, string text, string anchor = "start") =>
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" fill=\"{colour}\" text-anchor=\"{anchor}\">{SecurityElement.Escape(text)}</text>");

    private static void Append(StringBuilder text, FormattableString value) => text.Append(value.ToString(CultureInfo.InvariantCulture));
}

/// <param name="Label">The words above the statement.</param>
/// <param name="Statement">The price or the change.</param>
/// <param name="Picture">The real picture of exactly this item.</param>
public sealed record CardItem(string Label, string Statement, ItemPicture Picture);
