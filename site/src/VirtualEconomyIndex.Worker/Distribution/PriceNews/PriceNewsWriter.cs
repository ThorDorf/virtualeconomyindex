using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Writes the words and draws the picture of a price post.</summary>
public sealed class PriceNewsWriter(IStringLocalizer<PriceNewsText> text, IPriceTextFormatter prices, ISvgRasteriser rasteriser, TimeProvider timeProvider)
{
    public const string TopMoversType = "TopMovers";
    public const string SingleItemType = "SingleItem";

    /// <summary>The largest rises and falls of one game.</summary>
    public async Task<DistributionPostContent> WriteTopMoversAsync(IReadOnlyList<PriceMove> rises, IReadOnlyList<PriceMove> falls, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rises);
        ArgumentNullException.ThrowIfNull(falls);
        ArgumentNullException.ThrowIfNull(game);
        var first = rises[0];
        var today = Today();
        var svg = PriceCardSvg.RenderMoves(
            new PriceCardFrame(first.GameName, today, text["SourceNote"].Value, game.StageColour, game.GroundColour),
            text["MoversTitle"].Value,
            [.. rises.Select(RowOf)],
            [.. falls.Select(RowOf)]);
        return new DistributionPostContent(
            TopMoversType,
            KeyOf(TopMoversType, first.GameSlug),
            maximumLength => MoversText(rises, falls, game, maximumLength),
            $"/{first.GameSlug}/movers/gainers/",
            await DrawAsync(svg, cancellationToken).ConfigureAwait(false),
            text["MoversAlternativeText", first.GameName, today, Sentence(rises), Sentence(falls)].Value);
    }

    /// <summary>One item with its graph.</summary>
    public async Task<DistributionPostContent> WriteSingleItemAsync(PriceMove move, IReadOnlyList<decimal> closes, int historyDays, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(move);
        ArgumentNullException.ThrowIfNull(closes);
        ArgumentNullException.ThrowIfNull(game);
        var price = prices.FormatPrice(move.Price, move.CurrencyCode);
        var change = prices.FormatChangePercent(move.ChangePercent);
        var context = ContextOf(move, closes, historyDays);
        var svg = PriceCardSvg.RenderItem(
            new PriceCardFrame(move.GameName, Today(), text["SourceNote"].Value, game.StageColour, game.GroundColour),
            move.ItemName,
            price,
            new PriceCardChange(change + " " + text["InADay"].Value, move.Rises),
            text["GraphNote", historyDays].Value,
            [.. closes, move.Price]);
        return new DistributionPostContent(
            SingleItemType,
            KeyOf(SingleItemType, move.GameSlug),
            maximumLength => Fit(
                maximumLength,
                [text[move.Rises ? "ItemRises" : "ItemFalls", move.ItemName, prices.FormatChangePercent(Math.Abs(move.ChangePercent)).TrimStart('+'), price].Value, context],
                text["Hashtags", game.Hashtag].Value),
            move.PagePath,
            await DrawAsync(svg, cancellationToken).ConfigureAwait(false),
            text["ItemAlternativeText", move.ItemName, price, change, historyDays].Value);
    }

    /// <summary>The key of a post: one of each type for a game and day.</summary>
    public string KeyOf(string postType, string gameSlug) =>
        string.Create(CultureInfo.InvariantCulture, $"{postType}:{gameSlug}:{timeProvider.GetUtcNow():yyyy-MM-dd}");

    private string MoversText(IReadOnlyList<PriceMove> rises, IReadOnlyList<PriceMove> falls, PriceNewsGameOptions game, int maximumLength)
    {
        var closing = text["Hashtags", game.Hashtag].Value;
        var opening = text["MoversOpening", rises[0].GameName].Value;
        for (var count = Math.Max(rises.Count, falls.Count); count > 1; count--)
        {
            var whole = Join([opening, .. rises.Take(count).Select(LineOf), .. falls.Take(count).Select(LineOf)], closing);
            if (whole.Length <= maximumLength)
            {
                return whole;
            }
        }

        return Fit(maximumLength, [opening, LineOf(rises[0]), LineOf(falls[0])], closing);
    }

    private string LineOf(PriceMove move) =>
        text[move.Rises ? "RiseLine" : "FallLine", move.ItemName, prices.FormatChangePercent(move.ChangePercent), prices.FormatPrice(move.Price, move.CurrencyCode)].Value;

    /// <summary>What the last months say about the price. Past prices are partly calculated from sales, so it says "about".</summary>
    private string ContextOf(PriceMove move, IReadOnlyList<decimal> closes, int historyDays) =>
        move.Price > closes.Max() ? text["HighestInDays", historyDays].Value
        : move.Price < closes.Min() ? text["LowestInDays", historyDays].Value
        : text["BeforeDays", historyDays, prices.FormatPrice(closes[0], move.CurrencyCode)].Value;

    private PriceCardRow RowOf(PriceMove move) => new(
        move.ItemName,
        prices.FormatPrice(move.Price, move.CurrencyCode),
        new PriceCardChange(prices.FormatChangePercent(move.ChangePercent), move.Rises));

    private string Sentence(IReadOnlyList<PriceMove> moves) =>
        string.Join(", ", moves.Select(move => $"{move.ItemName} {prices.FormatChangePercent(move.ChangePercent)}"));

    private string Today() => timeProvider.GetUtcNow().ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    private Task<byte[]> DrawAsync(string svg, CancellationToken cancellationToken) =>
        rasteriser.RenderPngAsync(svg, PriceCardSvg.Width, PriceCardSvg.Height, cancellationToken);

    /// <summary>Leaves out lines from the end until the text fits; the first line is cut only when it is too long by itself.</summary>
    private static string Fit(int maximumLength, IReadOnlyList<string> lines, string closing)
    {
        for (var count = lines.Count; count > 0; count--)
        {
            var whole = Join(lines.Take(count), closing);
            if (whole.Length <= maximumLength)
            {
                return whole;
            }
        }

        return lines[0].Length <= maximumLength ? lines[0] : lines[0][..(maximumLength - 1)].TrimEnd() + "…";
    }

    private static string Join(IEnumerable<string> lines, string closing) => string.Join('\n', lines) + "\n\n" + closing;
}
