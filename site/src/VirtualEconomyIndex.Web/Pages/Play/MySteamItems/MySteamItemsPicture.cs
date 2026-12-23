using System.Globalization;
using System.Security;
using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Web.Components.ShareCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// Draws the one picture: the items on the colour of the most valuable one, what they are worth, what the year did, and where a
/// friend makes their own. It holds no name of the player. Sizes and colours are literal, because the output is a picture and not a page.
/// </summary>
public sealed class MySteamItemsPicture(
    IItemPictureReader pictures,
    IItemPictureColour pictureColour,
    ISvgRasteriser rasteriser,
    IOptions<MySteamItemsOptions> options,
    IStringLocalizer<MySteamItemsPicture> text)
{
    /// <summary>Four to five: the tallest picture that Discord, Reddit and Instagram show whole.</summary>
    public const int Width = 1080;
    public const int Height = 1350;

    /// <summary>The longest side a source picture is read at.</summary>
    private const int SourceSide = 512;
    private const int Margin = 60;
    private const int ItemsTop = 124;
    private const int ItemsBottom = 764;
    private const int Gap = 26;

    /// <summary>How much further down everything reaches when there is no line about the best item.</summary>
    private const int RoomWithoutBest = 110;
    /// <summary>The bevelled edge of such a photograph, which is cut away.</summary>
    private const int FrameEdge = 7;
    private const int QuantityHeight = 40;
    private const int FootTop = 1238;

    /// <summary>The width of a figure of the typeface as a share of its size, with the negative spacing of the total.</summary>
    private const double FigureWidth = 0.62;
    private const int LargestTotalSize = 200;
    private const int LongestName = 30;

    /// <summary>Items per row, the first row the largest, for one to nine items.</summary>
    private static readonly int[][] Rows = [[1], [2], [1, 2], [2, 2], [2, 3], [1, 2, 3], [2, 2, 3], [2, 3, 3], [2, 3, 4]];

    /// <summary>The hue step of the ground.</summary>
    public int? HueOf(MySteamItemsSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        return summary.Items.FirstOrDefault(item => pictureColour.HasClearColour(item.ImageKey)) is { } coloured
            ? pictureColour.GetHueStep(coloured.ImageKey)
            : pictureColour.GetHueStep(summary.Items.FirstOrDefault(item => item.ImageKey is not null)?.ImageKey);
    }

    public async Task<byte[]> DrawAsync(MySteamItemsSummary summary, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var shown = summary.Items.Where(item => !string.IsNullOrEmpty(item.ImageKey)).Take(options.Value.MaximumPictures).ToList();
        var best = summary.BestKeep;
        var loaded = await Task.WhenAll(shown.Append(best).Select(async item =>
            item is null ? null : await pictures.ReadAsync(item.ImageKey, SourceSide, hasPixels: false, cancellationToken)));
        var tiles = shown.Zip(loaded, (item, picture) => (Item: item, Picture: picture)).Where(tile => tile.Picture is not null).ToList();

        var svg = new StringBuilder(1024 * 1024);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Inter\" fill=\"{ShareCardPalette.BrightInk}\">");
        svg.Append("<defs><filter id=\"shadow\" filterUnits=\"userSpaceOnUse\" x=\"0\" y=\"0\" width=\"1080\" height=\"1350\"><feDropShadow dx=\"0\" dy=\"14\" stdDeviation=\"12\" flood-color=\"#000\" flood-opacity=\"0.28\"/></filter></defs>");
        Append(svg, $"<rect width=\"{Width}\" height=\"{Height}\" fill=\"{ShareCardPalette.Bright(HueOf(summary))}\"/>");
        AppendText(svg, Margin, 90, 42, 600, text["Heading"]);
        AppendText(svg, Width - Margin, 90, 42, 600, summary.Year.ToString(CultureInfo.InvariantCulture), "end");
        var room = best is null ? RoomWithoutBest : 0;
        AppendItems(svg, tiles.Select(tile => (tile.Item, tile.Picture!)).ToList(), ItemsBottom + room);
        AppendTotal(svg, summary, room);
        if (best is { ChangePercent: { } change })
        {
            AppendBest(svg, best, change, loaded[^1]);
        }

        Append(svg, $"<rect y=\"{FootTop}\" width=\"{Width}\" height=\"{Height - FootTop}\" fill=\"{ShareCardPalette.BrightInk}\"/><g fill=\"#fff\">");
        AppendText(svg, Margin, FootTop + 69, 36, 600, text["MakeYours"]);
        AppendText(svg, Width - Margin, FootTop + 69, 36, 500, text["Address"], "end");
        svg.Append("</g></svg>");
        return await rasteriser.RenderPngAsync(svg.ToString(), Width, Height, cancellationToken);
    }

    /// <summary>Whole dollars from 100, so that the total is read at once.</summary>
    internal static string Money(decimal amount) => amount.ToString(amount >= 100m ? "$#,##0" : "$0.00", CultureInfo.InvariantCulture);

    internal static string Percent(decimal percent) => (percent >= 0m ? "+" : "−") + Math.Abs(percent).ToString("#,##0", CultureInfo.InvariantCulture) + "%";

    private void AppendItems(StringBuilder svg, List<(MySteamItemsItem Item, ItemPicture Picture)> tiles, int bottom)
    {
        if (tiles.Count == 0)
        {
            return;
        }

        svg.Append("<g filter=\"url(#shadow)\">");
        var labels = new StringBuilder();
        var rows = Rows[Math.Min(tiles.Count, Rows.Length) - 1];
        var weights = rows.Select(count => 1 / Math.Sqrt(count)).ToList();
        var free = bottom - ItemsTop - (rows.Length - 1) * Gap;
        double top = ItemsTop;
        var index = 0;
        for (var row = 0; row < rows.Length; row++)
        {
            var height = free * weights[row] / weights.Sum();
            var width = (Width - 2.0 * Margin - (rows[row] - 1) * Gap) / rows[row];
            var hasQuantity = tiles.Skip(index).Take(rows[row]).Any(tile => tile.Item.Quantity > 1);
            var pictureHeight = height - (hasQuantity ? QuantityHeight : 0);
            for (var column = 0; column < rows[row]; column++, index++)
            {
                var left = Margin + column * (width + Gap);
                AppendPicture(svg, tiles[index].Item, tiles[index].Picture, left, top, width, pictureHeight);
                if (tiles[index].Item.Quantity > 1)
                {
                    AppendText(labels, (int)(left + width / 2), (int)(top + height), 32, 600, string.Create(CultureInfo.InvariantCulture, $"{tiles[index].Item.Quantity:#,##0}×"), "middle");
                }
            }

            top += height + Gap;
        }

        svg.Append("</g>").Append(labels);
    }

    private void AppendPicture(StringBuilder svg, MySteamItemsItem item, ItemPicture picture, double left, double top, double width, double height)
    {
        var scale = Math.Min(width / picture.Width, height / picture.Height);
        var (shownWidth, shownHeight) = (picture.Width * scale, picture.Height * scale);
        var (x, y) = (left + (width - shownWidth) / 2, top + (height - shownHeight) / 2);
        var clip = string.Empty;
        if (options.Value.FramedGameSlugs.Contains(item.GameSlug) || pictureColour.IsFramed(item.ImageKey))
        {
            // A photograph with its own background, as in Dota 2, is a card and not a cut-out object.
            var identifier = string.Create(CultureInfo.InvariantCulture, $"card-{x:0}-{y:0}");
            Append(svg, $"<defs><clipPath id=\"{identifier}\" clipPathUnits=\"userSpaceOnUse\"><rect x=\"{x + FrameEdge:0.#}\" y=\"{y + FrameEdge:0.#}\" width=\"{shownWidth - 2 * FrameEdge:0.#}\" height=\"{shownHeight - 2 * FrameEdge:0.#}\" rx=\"24\" ry=\"24\"/></clipPath></defs>");
            clip = $" clip-path=\"url(#{identifier})\"";
        }

        Append(svg, $"<g{clip}><image x=\"{x:0.#}\" y=\"{y:0.#}\" width=\"{shownWidth:0.#}\" height=\"{shownHeight:0.#}\" xlink:href=\"{picture.Address}\"/></g>");
    }

    private void AppendTotal(StringBuilder svg, MySteamItemsSummary summary, int room)
    {
        var total = Money(summary.Total);
        var size = (int)Math.Min(LargestTotalSize, (Width - 2 * Margin) / (total.Length * FigureWidth));
        AppendText(svg, Width / 2, 956 + room, size, 600, total, "middle", letterSpacing: -size / 20);
        var (change, amount) = summary.Change is { } dollars
            ? (dollars, Money(Math.Abs(dollars)))
            : (summary.ChangePercent ?? 0m, Percent(Math.Abs(summary.ChangePercent ?? 0m))[1..]);
        if (Math.Abs(change) < 0.5m)
        {
            AppendText(svg, Width / 2, 1040 + room, 46, 500, text[summary.PieceCount == 1 ? "OneItem" : "ItemCount", summary.PieceCount.ToString("#,##0", CultureInfo.InvariantCulture)], "middle");
            return;
        }

        AppendText(svg, Width / 2, 1040 + room, 46, 500, text[change > 0m ? "Up" : "Down", amount, summary.Year], "middle");
    }

    private void AppendBest(StringBuilder svg, MySteamItemsItem best, decimal change, ItemPicture? picture)
    {
        const int Top = 1090;
        const int BoxWidth = 190;
        const int BoxHeight = 124;
        var name = best.Title.Length <= LongestName ? best.Title : best.Title[..(LongestName - 1)].TrimEnd() + "…";
        var line = name + "  " + Percent(change);

        // Picture and words stand in the middle together; the width of the words is an estimate.
        var textWidth = Math.Min(line.Length * 23, Width - 2 * Margin - BoxWidth - Gap);
        var left = picture is null ? Margin : (Width - BoxWidth - Gap - textWidth) / 2;
        if (picture is not null)
        {
            svg.Append("<g filter=\"url(#shadow)\">");
            AppendPicture(svg, best, picture, left, Top, BoxWidth, BoxHeight);
            svg.Append("</g>");
            left += BoxWidth + Gap;
        }

        AppendText(svg, left, Top + 50, 34, 500, text[change > 0m ? "BestKeep" : "HeldUpBest"]);
        AppendText(svg, left, Top + 98, 42, 600, line);
    }

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string value, string anchor = "start", int letterSpacing = 0) =>
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" text-anchor=\"{anchor}\" letter-spacing=\"{letterSpacing}\" xml:space=\"preserve\">{SecurityElement.Escape(value)}</text>");

    private static void Append(StringBuilder svg, FormattableString value) => svg.Append(value.ToString(CultureInfo.InvariantCulture));
}
