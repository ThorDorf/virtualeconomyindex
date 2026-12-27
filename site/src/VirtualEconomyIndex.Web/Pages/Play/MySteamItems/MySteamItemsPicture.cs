using System.Globalization;
using System.Security;
using System.Text;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ShareCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Seo.OpenGraph;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// Draws the items on the colour of the most valuable one, the cash they bring, what the year did, and where a friend makes their own:
/// upright to keep and send, wide for the picture of a link. It holds no name of the player. Sizes and colours are literal, because the output is a picture and not a page.
/// </summary>
public sealed class MySteamItemsPicture(
    IItemPictureReader pictures,
    IItemPictureColour pictureColour,
    ISvgRasteriser rasteriser,
    IOwnedItemsQuery items,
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

    /// <summary>The size every service expects of the picture of a link.</summary>
    private const int WideWidth = OpenGraphHeadContributor.SocialImageWidth;
    private const int WideHeight = OpenGraphHeadContributor.SocialImageHeight;
    private const int WideColumn = 540;

    /// <summary>How much further down everything reaches when there is no line about the best item.</summary>
    private const int RoomWithoutBest = 110;
    private const int QuantityHeight = 40;
    private const int FootTop = 1238;

    /// <summary>The width of a figure of the typeface as a share of its size, with the negative spacing of the total.</summary>
    private const double FigureWidth = 0.62;
    private const int LargestTotalSize = 200;
    private const int LongestName = 30;

    /// <summary>Items per row, the first row the largest, for one to nine items.</summary>
    private static readonly int[][] Rows = [[1], [2], [1, 2], [2, 2], [2, 3], [1, 2, 3], [2, 2, 3], [2, 3, 3], [2, 3, 4]];

    /// <summary>The hue step of the ground, from the first picture with a clear colour.</summary>
    public int? HueOf(IEnumerable<string?> imageKeys)
    {
        var keys = imageKeys.Where(key => !string.IsNullOrEmpty(key)).ToList();
        return pictureColour.GetHueStep(keys.FirstOrDefault(pictureColour.HasClearColour) ?? keys.FirstOrDefault());
    }

    /// <param name="card">What the picture says.</param>
    /// <param name="isWide">The picture of a link instead of the upright one.</param>
    /// <param name="cancellationToken">Stops the drawing.</param>
    public async Task<byte[]> DrawAsync(MySteamItemsCard card, bool isWide, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(card);

        var best = isWide ? null : card.BestKeep;
        var known = await items.GetPicturesAsync([.. card.Items.Select(item => item.VariantIdentifier).Append(best?.VariantIdentifier ?? 0)], cancellationToken);
        async Task<Tile?> ReadAsync(int variantIdentifier, int quantity) =>
            known.TryGetValue(variantIdentifier, out var item)
            && await pictures.ReadAsync(item.ImageSourceUrl, SourceSide, largestPixelStep: 0, cancellationToken) is { } picture
                ? new Tile(HigherOrLowerItemName.Of(item.ItemName, item.VariantLabel, item.CategoryPath).Title, quantity, picture)
                : null;
        var tiles = (await Task.WhenAll(card.Items.Select(item => ReadAsync(item.VariantIdentifier, item.Quantity)))).OfType<Tile>().ToList();
        var ground = ShareCardPalette.Bright(HueOf(card.Items.Select(item => known.GetValueOrDefault(item.VariantIdentifier)?.ImageSourceUrl)));

        var (width, height) = isWide ? (WideWidth, WideHeight) : (Width, Height);
        var svg = new StringBuilder(1024 * 1024);
        Append(svg, $"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" font-family=\"Inter\" fill=\"{ShareCardPalette.BrightInk}\">");
        Append(svg, $"<defs><filter id=\"shadow\" filterUnits=\"userSpaceOnUse\" x=\"0\" y=\"0\" width=\"{width}\" height=\"{height}\"><feDropShadow dx=\"0\" dy=\"14\" stdDeviation=\"12\" flood-color=\"#000\" flood-opacity=\"0.28\"/></filter></defs>");
        Append(svg, $"<rect width=\"{width}\" height=\"{height}\" fill=\"{ground}\"/>");
        if (isWide)
        {
            AppendWide(svg, card, tiles);
        }
        else
        {
            var bestTile = best is null ? null : await ReadAsync(best.VariantIdentifier, 1);
            AppendUpright(svg, card, tiles, bestTile);
        }

        svg.Append("</svg>");
        return isWide
            ? await rasteriser.RenderAsync(svg.ToString(), width, height, [], asJpeg: true, cancellationToken)
            : await rasteriser.RenderPngAsync(svg.ToString(), width, height, cancellationToken);
    }

    /// <summary>Whole dollars from 100, so that the total is read at once.</summary>
    internal static string Money(decimal amount) => amount.ToString(amount >= 100m ? "$#,##0" : "$0.00", CultureInfo.InvariantCulture);

    internal static string Percent(decimal percent) => (percent >= 0m ? "+" : "−") + Math.Abs(percent).ToString("#,##0", CultureInfo.InvariantCulture) + "%";

    private void AppendUpright(StringBuilder svg, MySteamItemsCard card, List<Tile> tiles, Tile? best)
    {
        AppendText(svg, Margin, 90, 42, 600, text["Heading"]);
        AppendText(svg, Width - Margin, 90, 42, 600, card.Day.ToString("d MMM yyyy", CultureInfo.InvariantCulture), "end");
        var room = best is null ? RoomWithoutBest : 0;
        AppendItems(svg, tiles, Margin, ItemsTop, Width - 2 * Margin, ItemsBottom + room);
        var total = Money(card.Cash);
        var size = SizeOf(total, LargestTotalSize, Width - 2 * Margin);
        AppendText(svg, Width / 2, 956 + room, size, 600, total, "middle", letterSpacing: -size / 20);
        AppendText(svg, Width / 2, 1040 + room, 46, 500, YearOf(card) is { } year ? $"{text["Cash"].Value}  ·  {year}" : text["Cash"].Value, "middle");
        if (best is not null)
        {
            AppendBest(svg, best, card.BestKeep!.ChangePercent);
        }

        Append(svg, $"<rect y=\"{FootTop}\" width=\"{Width}\" height=\"{Height - FootTop}\" fill=\"{ShareCardPalette.BrightInk}\"/><g fill=\"#fff\">");
        AppendText(svg, Margin, FootTop + 69, 36, 600, text["MakeYours"]);
        AppendText(svg, Width - Margin, FootTop + 69, 36, 500, text["Address"], "end");
        svg.Append("</g>");
    }

    /// <summary>The words on the left, the items on the right.</summary>
    private void AppendWide(StringBuilder svg, MySteamItemsCard card, List<Tile> tiles)
    {
        AppendText(svg, Margin, 96, 38, 600, text["Heading"]);
        var total = Money(card.Cash);
        var size = SizeOf(total, LargestTotalSize, WideColumn - Margin);
        AppendText(svg, Margin, 340, size, 600, total, letterSpacing: -size / 20);
        AppendText(svg, Margin, 406, 40, 500, text["Cash"]);
        AppendText(svg, Margin, 560, 38, 600, text["Yours"]);
        AppendItems(svg, tiles, WideColumn + Margin, Margin, WideWidth - WideColumn - 2 * Margin, WideHeight - Margin);
    }

    private string? YearOf(MySteamItemsCard card) => card.ChangePercent is { } change && change != 0
        ? text[change > 0 ? "Up" : "Down", Percent(change)[1..], card.Year].Value
        : null;

    private static int SizeOf(string total, int largest, int width) => (int)Math.Min(largest, width / (total.Length * FigureWidth));

    private static void AppendItems(StringBuilder svg, List<Tile> tiles, int areaLeft, int areaTop, int areaWidth, int areaBottom)
    {
        if (tiles.Count == 0)
        {
            return;
        }

        svg.Append("<g filter=\"url(#shadow)\">");
        var labels = new StringBuilder();
        var rows = Rows[Math.Min(tiles.Count, Rows.Length) - 1];
        var weights = rows.Select(count => 1 / Math.Sqrt(count)).ToList();
        var free = areaBottom - areaTop - (rows.Length - 1) * Gap;
        double top = areaTop;
        var index = 0;
        for (var row = 0; row < rows.Length; row++)
        {
            var height = free * weights[row] / weights.Sum();
            var width = (areaWidth - (rows[row] - 1.0) * Gap) / rows[row];
            var hasQuantity = tiles.Skip(index).Take(rows[row]).Any(tile => tile.Quantity > 1);
            var pictureHeight = height - (hasQuantity ? QuantityHeight : 0);
            for (var column = 0; column < rows[row]; column++, index++)
            {
                var left = areaLeft + column * (width + Gap);
                AppendPicture(svg, tiles[index].Picture, left, top, width, pictureHeight);
                if (tiles[index].Quantity > 1)
                {
                    AppendText(labels, (int)(left + width / 2), (int)(top + height), 32, 600, string.Create(CultureInfo.InvariantCulture, $"{tiles[index].Quantity:#,##0}×"), "middle");
                }
            }

            top += height + Gap;
        }

        svg.Append("</g>").Append(labels);
    }

    private static void AppendPicture(StringBuilder svg, ItemPicture picture, double left, double top, double width, double height)
    {
        var scale = Math.Min(width / picture.Width, height / picture.Height);
        var (shownWidth, shownHeight) = (picture.Width * scale, picture.Height * scale);
        var (x, y) = (left + (width - shownWidth) / 2, top + (height - shownHeight) / 2);
        Append(svg, $"<image x=\"{x:0.#}\" y=\"{y:0.#}\" width=\"{shownWidth:0.#}\" height=\"{shownHeight:0.#}\" xlink:href=\"{picture.Address}\"/>");
    }

    private void AppendBest(StringBuilder svg, Tile best, int change)
    {
        const int Top = 1090;
        const int BoxWidth = 190;
        const int BoxHeight = 124;
        var name = best.Title.Length <= LongestName ? best.Title : best.Title[..(LongestName - 1)].TrimEnd() + "…";
        var line = name + "  " + Percent(change);

        // Picture and words stand in the middle together; the width of the words is an estimate.
        var textWidth = Math.Min(line.Length * 23, Width - 2 * Margin - BoxWidth - Gap);
        var left = (Width - BoxWidth - Gap - textWidth) / 2;
        svg.Append("<g filter=\"url(#shadow)\">");
        AppendPicture(svg, best.Picture, left, Top, BoxWidth, BoxHeight);
        svg.Append("</g>");
        left += BoxWidth + Gap;

        AppendText(svg, left, Top + 50, 34, 500, text[change > 0 ? "BestKeep" : "HeldUpBest"]);
        AppendText(svg, left, Top + 98, 42, 600, line);
    }

    private static void AppendText(StringBuilder svg, int x, int y, int size, int weight, string value, string anchor = "start", int letterSpacing = 0) =>
        Append(svg, $"<text x=\"{x}\" y=\"{y}\" font-size=\"{size}\" font-weight=\"{weight}\" text-anchor=\"{anchor}\" letter-spacing=\"{letterSpacing}\" xml:space=\"preserve\">{SecurityElement.Escape(value)}</text>");

    private static void Append(StringBuilder svg, FormattableString value) => svg.Append(value.ToString(CultureInfo.InvariantCulture));

    private sealed record Tile(string Title, int Quantity, ItemPicture Picture);
}
