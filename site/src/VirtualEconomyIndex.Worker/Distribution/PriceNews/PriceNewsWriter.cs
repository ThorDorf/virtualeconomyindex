using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Writes the words and draws the picture of a price post: one sentence, one picture and the page of the item.</summary>
public sealed partial class PriceNewsWriter(
    IStringLocalizer<PriceNewsText> text,
    IPriceTextFormatter prices,
    ISvgRasteriser rasteriser,
    IItemPictureReader pictures,
    TimeProvider timeProvider)
{
    public const string SingleItemType = "SingleItem";

    /// <summary>What happened to the price of one item; null when the picture that the game should show cannot be had.</summary>
    public async Task<DistributionPostContent?> WriteAsync(PriceMove move, PriceStory story, IReadOnlyList<decimal> closes, DateTime since, PriceNewsGameOptions game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(move);
        ArgumentNullException.ThrowIfNull(story);
        ArgumentNullException.ThrowIfNull(closes);
        ArgumentNullException.ThrowIfNull(game);
        var price = PriceOf(move.Price, move.CurrencyCode);
        var startPrice = PriceOf(closes[0], move.CurrencyCode);
        var percent = Math.Abs(story.ChangePercent).ToString("0", CultureInfo.InvariantCulture) + "%";
        var days = (int)(timeProvider.GetUtcNow().UtcDateTime.Date - since.Date).TotalDays;
        var month = since.ToString("MMMM", CultureInfo.InvariantCulture);
        var picture = game.ShowsPictures ? await pictures.ReadAsync(move.ImageSourceUrl, game.PictureSide, game.HasPixelPictures, cancellationToken).ConfigureAwait(false) : null;
        if (game.ShowsPictures && picture is null)
        {
            return null;
        }

        var card = new PriceCard(
            move.ItemName,
            game.Name,
            text[story.Kind + "Statement", (story.ChangePercent < 0 ? "−" : "+") + percent].Value,
            text[story.Kind + "Period", month, days].Value,
            text["Start", since.ToString("d MMM", CultureInfo.InvariantCulture), startPrice].Value,
            text["Now", price].Value,
            story.ChangePercent < 0,
            picture,
            [.. closes, move.Price]);
        var sentence = text[story.Kind + "Sentence", move.ItemName, price, month, days, text[story.ChangePercent < 0 ? "Down" : "Up"].Value, percent, startPrice].Value;
        return new DistributionPostContent(
            SingleItemType,
            KeyOf(move.GameSlug),
            maximumLength => Post(sentence, game, maximumLength),
            move.PagePath,
            await rasteriser.RenderPngAsync(PriceCardSvg.Render(card), PriceCardSvg.Width, PriceCardSvg.Height, cancellationToken).ConfigureAwait(false),
            text["GraphDescription", sentence, days].Value);
    }

    /// <summary>The key of the first post for a game and day.</summary>
    public string KeyOf(string gameSlug) =>
        string.Create(CultureInfo.InvariantCulture, $"{SingleItemType}:{gameSlug}:{timeProvider.GetUtcNow():yyyy-MM-dd}");

    /// <summary>Long numbers as players write them: 17.2m gp, 662k gp.</summary>
    private string PriceOf(decimal price, string currencyCode) =>
        LongNumber().Replace(prices.FormatPrice(price, currencyCode), match =>
        {
            var number = decimal.Parse(match.Value, NumberStyles.Number, CultureInfo.InvariantCulture);
            var (amount, unit) = number >= 1_000_000_000 ? (number / 1_000_000_000, "b") : number >= 1_000_000 ? (number / 1_000_000, "m") : (number / 1000, "k");
            return amount.ToString(amount >= 100 ? "0" : amount >= 10 ? "0.#" : "0.##", CultureInfo.InvariantCulture) + unit;
        });

    [GeneratedRegex(@"(\d{1,3}(,\d{3}){2,}|\d{3},\d{3})(\.\d+)?", RegexOptions.CultureInvariant)]
    private static partial Regex LongNumber();

    private string Post(string sentence, PriceNewsGameOptions game, int maximumLength)
    {
        var whole = sentence + " " + text["Hashtags", game.Hashtag].Value;
        return whole.Length <= maximumLength ? whole
            : sentence.Length <= maximumLength ? sentence
            : sentence[..(maximumLength - 1)].TrimEnd() + "…";
    }
}
