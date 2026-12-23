using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Writes the words and draws the picture of a price post: one sentence and one picture.</summary>
public sealed class PriceNewsWriter(
    IStringLocalizer<PriceNewsText> text,
    IPriceTextFormatter prices,
    ISvgRasteriser rasteriser,
    IDrawingStore drawings,
    DrawingChooser chooser,
    TimeProvider timeProvider)
{
    public const string SingleItemType = "SingleItem";
    public const string QuestionType = "WhichCostsMore";
    public const string SwapType = "Swap";

    private const string GamePath = "/play/higher-or-lower/";

    /// <summary>What happened to the price of one item.</summary>
    public async Task<DistributionPostContent> WriteStoryAsync(PriceMove move, PriceStory story, IReadOnlyList<decimal> closes, DateTime since, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(move);
        ArgumentNullException.ThrowIfNull(story);
        ArgumentNullException.ThrowIfNull(closes);
        ArgumentNullException.ThrowIfNull(game);
        var price = prices.FormatPrice(move.Price, move.CurrencyCode);
        var percent = Math.Abs(story.ChangePercent).ToString("0", CultureInfo.InvariantCulture) + "%";
        var change = (story.ChangePercent < 0 ? "−" : "+") + percent;
        var days = (int)(timeProvider.GetUtcNow().UtcDateTime.Date - since.Date).TotalDays;
        var month = since.ToString("MMMM", CultureInfo.InvariantCulture);
        var name = PriceCardSvg.Shorten(move.ItemName);
        var (drawingName, colour) = chooser.Choose(move.ItemName, move.ImageSourceUrl, game);
        var svg = PriceCardSvg.RenderStory(
            text[story.Kind + "Statement", change, days].Value,
            text[story.Kind + "Explanation", name, month].Value,
            price,
            game.Name,
            drawingName is null ? null : await drawings.ReadAsync(drawingName, cancellationToken).ConfigureAwait(false),
            PriceCardColours.Of(colour),
            [.. closes, move.Price]);
        var direction = text[story.ChangePercent < 0 ? "Down" : "Up"].Value;
        var sentence = text[story.Kind + "Sentence", move.ItemName, price, month, days, direction, percent].Value;
        return new DistributionPostContent(
            SingleItemType,
            KeyOf(SingleItemType, move.GameSlug),
            maximumLength => Post(sentence, game, maximumLength),
            move.PagePath,
            await DrawAsync(svg, cancellationToken).ConfigureAwait(false),
            text["GraphDescription", sentence, days].Value);
    }

    /// <summary>A question to the reader; the picture holds the answer upside down.</summary>
    public async Task<DistributionPostContent?> WriteQuestionAsync(KnownItem left, KnownItem right, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(game);
        if (await SideOfAsync(left, game, cancellationToken).ConfigureAwait(false) is not { } leftSide
            || await SideOfAsync(right, game, cancellationToken).ConfigureAwait(false) is not { } rightSide)
        {
            return null;
        }

        var answer = text["Answer", left.Name, prices.FormatPrice(left.Price, left.CurrencyCode), right.Name, prices.FormatPrice(right.Price, right.CurrencyCode)].Value;
        var svg = PriceCardSvg.RenderQuestion(text["Question"].Value, game.Name, leftSide, rightSide, answer);
        var sentence = text["QuestionSentence", left.Name, right.Name].Value;
        return new DistributionPostContent(
            QuestionType,
            KeyOf(QuestionType, left.GameSlug),
            maximumLength => Post(sentence, game, maximumLength),
            GamePath,
            await DrawAsync(svg, cancellationToken).ConfigureAwait(false),
            text["QuestionDescription", sentence, answer].Value);
    }

    /// <summary>What a dear thing buys of a cheaper one.</summary>
    public async Task<DistributionPostContent?> WriteSwapAsync(KnownItem dear, KnownItem cheap, int copies, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dear);
        ArgumentNullException.ThrowIfNull(cheap);
        ArgumentNullException.ThrowIfNull(game);
        if (await SideOfAsync(cheap, game, cancellationToken).ConfigureAwait(false) is not { } side
            || await SideOfAsync(dear, game, cancellationToken).ConfigureAwait(false) is not { } dearSide)
        {
            return null;
        }

        var svg = PriceCardSvg.RenderSwap(text["Swap", dear.Name].Value, text["SwapResult", copies, cheap.Name].Value, game.Name, dearSide.Picture, side.Picture, side.Colours, copies);
        var sentence = text["SwapSentence", dear.Name, copies, cheap.Name].Value;
        return new DistributionPostContent(
            SwapType,
            KeyOf(SwapType, dear.GameSlug),
            maximumLength => Post(sentence, game, maximumLength),
            dear.PagePath,
            await DrawAsync(svg, cancellationToken).ConfigureAwait(false),
            text["SwapDescription", dear.Name, copies, cheap.Name].Value);
    }

    /// <summary>The key of the first post of a type for a game and day.</summary>
    public string KeyOf(string postType, string gameSlug) =>
        string.Create(CultureInfo.InvariantCulture, $"{postType}:{gameSlug}:{timeProvider.GetUtcNow():yyyy-MM-dd}");

    private async Task<PriceCardSide?> SideOfAsync(KnownItem item, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        var (drawingName, colour) = chooser.Choose(item.Name, null, game);
        return drawingName is not null && await drawings.ReadAsync(drawingName, cancellationToken).ConfigureAwait(false) is { } picture
            ? new PriceCardSide(item.Name, picture, PriceCardColours.Of(colour))
            : null;
    }

    private Task<byte[]> DrawAsync(string svg, CancellationToken cancellationToken) =>
        rasteriser.RenderPngAsync(svg, PriceCardSvg.Size, PriceCardSvg.Size, cancellationToken);

    private string Post(string sentence, PriceNewsGameOptions game, int maximumLength)
    {
        var whole = sentence + " " + text["Hashtags", game.Hashtag].Value;
        return whole.Length <= maximumLength ? whole
            : sentence.Length <= maximumLength ? sentence
            : sentence[..(maximumLength - 1)].TrimEnd() + "…";
    }
}
