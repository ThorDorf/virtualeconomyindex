using System.Globalization;
using System.Security;
using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>What the picture of a price story says.</summary>
/// <param name="ItemName">The item, as its page calls it.</param>
/// <param name="GameName">Its game.</param>
/// <param name="Statement">The large words, such as a percentage.</param>
/// <param name="Period">What the statement covers, such as "since September".</param>
/// <param name="StartText">The day and price at the left end of the graph.</param>
/// <param name="EndText">The price now.</param>
/// <param name="Falls">Whether the price fell; decides the colour.</param>
/// <param name="Picture">The picture of the item, or null.</param>
/// <param name="Closes">The prices of the graph, oldest first.</param>
public sealed record PriceCard(
    string ItemName,
    string GameName,
    string Statement,
    string Period,
    string StartText,
    string EndText,
    bool Falls,
    ItemPicture? Picture,
    IReadOnlyList<decimal> Closes);

/// <summary>
/// The picture of an automatic post: the item, what its price did and the line of its price, so that it is understood without
/// the text beside it. It holds literal sizes, because its output is a picture and not a page.
/// </summary>
public static class PriceCardSvg
{
    /// <summary>The shape of a link card, so that every platform shows the whole picture.</summary>
    public const int Width = 1200;

    public const int Height = 630;

    private const int Margin = 56;
    private const int Inner = Width - 2 * Margin;
    private const int GraphTop = 370;
    private const int GraphBottom = 570;
    private const int PictureCentre = 960;
    private const int PictureMiddle = 215;
    private const int WordsWidth = 660;
    private const int NameLength = 34;

    /// <summary>The average width of a bold letter, as a part of the font size.</summary>
    private const double LetterWidth = 0.57;

    /// <summary>The embedded font holds the characters before this one and some punctuation.</summary>
    private const char LastLatinCharacter = '\u0100';

    public static string Render(PriceCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var (paper, ground, ink, strong) = card.Falls ? ("#fff1ef", "#ffd3ce", "#2b0f0d", "#c8261c") : ("#ecfaf0", "#c3ecd0", "#0c2716", "#12853f");
        var svg = new StringBuilder(8192);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\">");
        Append(svg, $"<rect width=\"{Width}\" height=\"{Height}\" fill=\"{paper}\"/>");
        AppendGraph(svg, card.Closes, ground, strong);

        var name = Shorten(card.ItemName);
        var wordsWidth = card.Picture is null ? Inner : WordsWidth;
        AppendText(svg, Margin, 66, 28, 500, ink, card.GameName);
        AppendText(svg, Margin, 126, Fit(name, wordsWidth, 58), 700, ink, name);
        AppendText(svg, Margin - 4, 278, Fit(card.Statement, wordsWidth, 170), 700, strong, card.Statement);
        AppendText(svg, Margin, 330, 38, 600, ink, card.Period);
        if (card.Picture is { } picture)
        {
            Append(svg, $"<image xlink:href=\"{picture.Address}\" x=\"{PictureCentre - picture.Width / 2}\" y=\"{PictureMiddle - picture.Height / 2}\" width=\"{picture.Width}\" height=\"{picture.Height}\"/>");
        }

        AppendText(svg, Margin, 600, 32, 600, ink, card.StartText);
        AppendText(svg, Width - Margin, 600, 32, 700, ink, card.EndText, "end");
        return svg.Append("</svg>").ToString();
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

    private static int Fit(string text, int width, int largest) => (int)Math.Min(largest, width / (LetterWidth * Math.Max(1, text.Length)));

    private static void AppendGraph(StringBuilder svg, IReadOnlyList<decimal> closes, string ground, string line)
    {
        // The line above the words is zero, so that half the price is half the height.
        var highest = closes.Max();
        var points = new StringBuilder();
        for (var index = 0; index < closes.Count; index++)
        {
            Append(points, $"{(double)Width * index / (closes.Count - 1):0.#},{GraphBottom - (double)(closes[index] / highest) * (GraphBottom - GraphTop):0.#} ");
        }

        Append(svg, $"<polygon points=\"{points}{Width},{Height} 0,{Height}\" fill=\"{ground}\"/>");
        Append(svg, $"<polyline points=\"{points}\" fill=\"none\" stroke=\"{line}\" stroke-width=\"7\" stroke-linejoin=\"round\"/>");
    }

    private static bool IsInFont(char character) => character is >= ' ' and < LastLatinCharacter or '™' or '’' or '–' or '−' or '…';

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string colour, string text, string anchor = "start") =>
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" fill=\"{colour}\" text-anchor=\"{anchor}\">{SecurityElement.Escape(text)}</text>");

    private static void Append(StringBuilder text, FormattableString value) => text.Append(value.ToString(CultureInfo.InvariantCulture));
}
