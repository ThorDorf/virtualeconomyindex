using System.Globalization;
using System.Security;
using System.Text;
using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Components.ShareCard;

/// <summary>
/// The share card in the look of an item stage: the name, a large value and the price line on its ground from edge to edge.
/// Always dark, 1200 by 630. This folder may hold literal sizes and colours, because its output is a picture and not a page.
/// </summary>
public sealed class ShareCardSvgRenderer(IWebHostEnvironment environment) : IShareCardSvgRenderer
{
    public const int Width = 1200;
    public const int Height = 630;

    private const int Margin = 64;
    private const int TitleLineLength = 36;
    private const int LineTop = 400;
    private const int LineBottom = 540;
    private const int MarkGap = 20;
    private const int MaximumMarkSize = 100;

    /// <summary>The embedded font holds the characters before this one and some punctuation.</summary>
    private const char LastLatinCharacter = '\u0100';

    /// <summary>The empty edge <see cref="SparklineRenderer"/> leaves around a line.</summary>
    private const int LinePadding = 2;

    private readonly Lazy<string> logo = new(() => ReadLogo(environment));

    public string Render(ShareCardModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Picture is { } picture)
        {
            return ItemShareCardSvgRenderer.RenderItem(model, picture);
        }

        var titleLines = BreakTitle(model.Title);
        var valueBaseline = titleLines.Count == 1 ? 306 : 356;
        var svg = new StringBuilder(8192);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\" fill=\"{ShareCardPalette.Ink}\">");
        Append(svg, $"<rect width=\"{Width}\" height=\"{Height}\" fill=\"{ShareCardPalette.Stage(model.HueStep)}\"/>");
        AppendLine(svg, model);
        AppendMarks(svg, model.Marks ?? []);
        svg.Append(logo.Value);
        AppendText(svg, Width - Margin, 91, 26, 500, model.DateText, alignRight: true);

        for (var index = 0; index < titleLines.Count; index++)
        {
            AppendText(svg, Margin, 178 + index * 58, 50, 600, titleLines[index]);
        }

        AppendText(svg, Margin - 4, valueBaseline, 116, 600, model.ValueText, letterSpacing: -4);
        AppendChange(svg, model, valueBaseline);
        AppendText(svg, Margin, 594, 26, 600, "virtualeconomyindex.com");
        AppendText(svg, Width - Margin, 594, 26, 500, model.SourceNote, alignRight: true);
        return svg.Append("</svg>").ToString();
    }

    /// <summary>At most two lines, broken at a space; a longer name ends in an ellipsis. Characters the font lacks are left out: the star of knives and gloves and Chinese names, which have an English one beside them.</summary>
    internal static IReadOnlyList<string> BreakTitle(string title)
    {
        var text = InFont(title);
        if (text.Length <= TitleLineLength)
        {
            return [text];
        }

        var space = text.LastIndexOf(' ', TitleLineLength);
        var first = space > 0 ? text[..space] : text[..TitleLineLength];
        var second = text[first.Length..].TrimStart();
        return [first, second.Length <= TitleLineLength ? second : second[..(TitleLineLength - 1)].TrimEnd() + "…"];
    }

    /// <summary>The text without the characters the font lacks.</summary>
    internal static string InFont(string text) => string.Join(' ', string.Concat(text.Where(IsInFont)).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static bool IsInFont(char character) => character is >= ' ' and < LastLatinCharacter or '™' or '’' or '–' or '…';

    private static void AppendChange(StringBuilder svg, ShareCardModel model, int valueBaseline)
    {
        if (model.ChangeText is null)
        {
            return;
        }

        var baseline = valueBaseline + 56;
        var hasArrow = !model.ChangeText.StartsWith('0');
        if (hasArrow)
        {
            var rises = model.ChangePercent > 0m;
            Append(svg, $"<path d=\"{(rises ? $"M{Margin} {baseline - 2}h28l-14 -24z" : $"M{Margin} {baseline - 26}h28l-14 24z")}\" fill=\"{(rises ? ShareCardPalette.Gain : ShareCardPalette.Loss)}\"/>");
        }

        AppendText(svg, hasArrow ? Margin + 42 : Margin, baseline, 34, 500, model.ChangeText + " " + model.ChangeWindow);
    }

    private static void AppendLine(StringBuilder svg, ShareCardModel model)
    {
        var line = SparklineRenderer.Render(model.Closes, Width + 2 * LinePadding, LineBottom - LineTop);
        if (line.IsEmpty)
        {
            return;
        }

        var last = line.PolylinePoints[(line.PolylinePoints.LastIndexOf(',') + 1)..];
        var right = Width + LinePadding;
        var bottom = Height - LineTop;
        Append(svg, $"<g transform=\"translate(-{LinePadding} {LineTop})\"><polygon points=\"{line.PolylinePoints} {right},{bottom} {LinePadding},{bottom}\" fill=\"{ShareCardPalette.Ground(model.HueStep)}\"/>");
        Append(svg, $"<polyline points=\"{line.PolylinePoints}\" fill=\"none\" stroke=\"{ShareCardPalette.Ink}\" stroke-width=\"5\" stroke-linejoin=\"round\"/><circle cx=\"{right}\" cy=\"{last}\" r=\"12\"/></g>");
    }

    /// <summary>One round mark per answer. The sign says right or wrong, not the colour alone.</summary>
    private static void AppendMarks(StringBuilder svg, IReadOnlyList<bool> marks)
    {
        if (marks.Count == 0)
        {
            return;
        }

        var size = Math.Min(MaximumMarkSize, (Width - 2 * Margin - MarkGap * (marks.Count - 1)) / marks.Count);
        for (var index = 0; index < marks.Count; index++)
        {
            var (colour, sign) = marks[index] ? (ShareCardPalette.Gain, "M30 52l14 14l27 -31") : (ShareCardPalette.Loss, "M34 34l32 32M66 34l-32 32");
            var scale = size / 100.0;
            Append(svg, $"<g transform=\"translate({Margin + index * (size + MarkGap)} {LineTop}) scale({scale})\"><circle cx=\"50\" cy=\"50\" r=\"50\" fill=\"{colour}\"/>");
            Append(svg, $"<path d=\"{sign}\" fill=\"none\" stroke=\"{ShareCardPalette.Stage(null)}\" stroke-width=\"10\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></g>");
        }
    }

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string text, bool alignRight = false, int letterSpacing = 0)
    {
        var anchor = alignRight ? " text-anchor=\"end\"" : string.Empty;
        var spacing = letterSpacing == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $" letter-spacing=\"{letterSpacing}\"");
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\"{anchor}{spacing}>{SecurityElement.Escape(text)}</text>");
    }

    private static void Append(StringBuilder svg, FormattableString value) => svg.Append(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>The logo of the site, 40 pixels high, in the ink colour.</summary>
    private static string ReadLogo(IWebHostEnvironment environment)
    {
        using var reader = new StreamReader(environment.WebRootFileProvider.GetFileInfo("images/logo-full.svg").CreateReadStream());
        var file = reader.ReadToEnd();
        var paths = file[(file.IndexOf('>', StringComparison.Ordinal) + 1)..file.LastIndexOf("</svg>", StringComparison.Ordinal)];
        return "<g transform=\"translate(64 60) scale(1.25)\">" + paths.Replace("currentColor", ShareCardPalette.Ink, StringComparison.Ordinal) + "</g>";
    }
}
