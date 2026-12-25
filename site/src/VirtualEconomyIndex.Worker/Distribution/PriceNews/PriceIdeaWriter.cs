using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Makes a post from an idea and the prices of the moment.</summary>
public sealed class PriceIdeaWriter(
    IPricedItemReader items,
    IPriceHistoryQuery history,
    IItemPictureReader pictures,
    IPriceTextFormatter prices,
    ISvgRasteriser rasteriser,
    IOptions<PriceNewsOptions> options,
    TimeProvider timeProvider)
{
    public const string PostType = "Idea";

    private const string Period = "in a year";
    private const int LargeSide = 1000;
    private const int ChangeSide = 520;
    private const int HalfSide = 540;
    private const int SmallSide = 300;
    private const int BasketSide = 240;
    private const int LargestHeap = 60;
    private const int PixelSide = 560;
    private const decimal TimesFrom = 3m;

    /// <summary>Null while the idea is not true, or when a price, a page or a real picture is missing.</summary>
    public async Task<DistributionPostContent?> WriteAsync(PriceIdeaOptions idea, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(idea);
        if (await FindAsync(idea.First, cancellationToken).ConfigureAwait(false) is not { } first)
        {
            return null;
        }

        var second = idea.Second is null ? null : await FindAsync(idea.Second, cancellationToken).ConfigureAwait(false);
        var card = (idea.Kind, second) switch
        {
            (PriceIdeaKind.OneItem, _) => await OneItemAsync(idea, first, cancellationToken).ConfigureAwait(false),
            (PriceIdeaKind.Basket, _) => await BasketAsync(idea, first, cancellationToken).ConfigureAwait(false),
            (PriceIdeaKind.Quote, _) => await QuoteAsync(idea, first, second, cancellationToken).ConfigureAwait(false),
            (PriceIdeaKind.Counted, _) => await CountedAsync(idea, first, cancellationToken).ConfigureAwait(false),
            (PriceIdeaKind.Heap, { } other) => await HeapAsync(idea, first, other, cancellationToken).ConfigureAwait(false),
            (PriceIdeaKind.YearChange, _) => await YearChangeAsync(idea, first, cancellationToken).ConfigureAwait(false),
            (PriceIdeaKind.YearRace, { } other) => await YearRaceAsync(idea, first, other, cancellationToken).ConfigureAwait(false),
            (_, { } other) => await CompareAsync(idea, first, other, cancellationToken).ConfigureAwait(false),
            _ => null,
        };
        if (card is null)
        {
            return null;
        }

        var sentence = card.Words(idea.Text);
        var whole = $"{sentence} {HashtagsOf(idea)}";
        return new DistributionPostContent(
            PostType,
            KeyOf(idea),
            maximumLength => whole.Length <= maximumLength ? whole : sentence,
            first.PagePath,
            await rasteriser.RenderPngAsync(card.Svg, PriceCardSvg.Width, PriceCardSvg.Height, cancellationToken).ConfigureAwait(false),
            card.Description,
            card.Words(idea.Reply),
            string.Format(CultureInfo.InvariantCulture, options.Value.LinkTitle, PriceCardSvg.Shorten(first.Name)));
    }

    public static string KeyOf(PriceIdeaOptions idea) => $"{PostType}:{idea?.Name}";

    /// <summary>One for each game in the post, because each game has feeds of its own.</summary>
    private string HashtagsOf(PriceIdeaOptions idea) =>
        string.Join(' ', new[] { idea.First, idea.Second }.OfType<PriceIdeaItemOptions>().Select(item => "#" + options.Value.Games[item.Game].Hashtag).Distinct());

    private Task<PricedItem?> FindAsync(PriceIdeaItemOptions item, CancellationToken cancellationToken) =>
        items.ReadAsync(item, options.Value.Games[item.Game].MinimumOffers, timeProvider.GetUtcNow().UtcDateTime.AddHours(-options.Value.MaximumAgeHours), cancellationToken);

    private async Task<Card?> CompareAsync(PriceIdeaOptions idea, PricedItem first, PricedItem second, CancellationToken cancellationToken)
    {
        var isOneItem = idea.Kind == PriceIdeaKind.TwoStates;
        if (PriceIdeaCheck.Times(idea, first.Price, second.Price) is not { } times
            || await CardItemAsync(idea.First, first, PriceOf(first, first.Price), isOneItem ? LargeSide : HalfSide, cancellationToken).ConfigureAwait(false) is not { } firstCard
            || await CardItemAsync(idea.Second!, second, PriceOf(second, second.Price), HalfSide, cancellationToken).ConfigureAwait(false) is not { } secondCard)
        {
            return null;
        }

        return new Card(
            isOneItem ? PriceCardSvg.TwoStates(firstCard, secondCard, idea.Grounds) : PriceCardSvg.SideBySide(firstCard, secondCard, idea.Grounds),
            Words(PriceOf(first, first.Price), string.Empty, PriceOf(second, second.Price), times),
            $"{firstCard.Label}: {firstCard.Statement}. {secondCard.Label}: {secondCard.Statement}.");
    }

    private async Task<Card?> OneItemAsync(PriceIdeaOptions idea, PricedItem item, CancellationToken cancellationToken) =>
        PriceIdeaCheck.Times(idea, item.Price, idea.ComparedWith) is { } times
        && await CardItemAsync(idea.First, item, PriceOf(item, item.Price), LargeSide, cancellationToken).ConfigureAwait(false) is { } card
            ? new Card(PriceCardSvg.OneItem(card, idea.Grounds), Words(PriceOf(item, item.Price), string.Empty, string.Empty, times), $"{card.Label}: {card.Statement}.")
            : null;

    private async Task<Card?> QuoteAsync(PriceIdeaOptions idea, PricedItem first, PricedItem? second, CancellationToken cancellationToken)
    {
        var side = idea.Second is null ? LargeSide : HalfSide;
        if (PriceIdeaCheck.Times(idea, first.Price, second?.Price ?? idea.ComparedWith) is not { } times
            || await CardItemAsync(idea.First, first, PriceOf(first, first.Price), side, cancellationToken).ConfigureAwait(false) is not { } firstCard)
        {
            return null;
        }

        if (idea.Second is null)
        {
            return new Card(
                PriceCardSvg.Quote(firstCard, idea.First.Quote, idea.Grounds),
                Words(firstCard.Statement, string.Empty, string.Empty, times),
                QuoteDescription(firstCard, idea.First));
        }

        return second is not null
            && await CardItemAsync(idea.Second, second, PriceOf(second, second.Price), side, cancellationToken).ConfigureAwait(false) is { } secondCard
            ? new Card(
                PriceCardSvg.TwoQuotes(firstCard, idea.First.Quote, secondCard, idea.Second.Quote, idea.Grounds),
                Words(firstCard.Statement, string.Empty, secondCard.Statement, times),
                $"{QuoteDescription(firstCard, idea.First)} {QuoteDescription(secondCard, idea.Second)}")
            : null;
    }

    private static string QuoteDescription(CardItem card, PriceIdeaItemOptions item) => $"{card.Label}, {card.Statement}. The game describes it as: “{item.Quote}”";

    private async Task<Card?> BasketAsync(PriceIdeaOptions idea, PricedItem first, CancellationToken cancellationToken)
    {
        if (await OthersAsync(idea, BasketSide, cancellationToken).ConfigureAwait(false) is not { } others
            || PriceIdeaCheck.Times(idea, first.Price, others.Sum(other => other.Item.Price)) is not { } times
            || await CardItemAsync(idea.First, first, PriceOf(first, first.Price), HalfSide, cancellationToken).ConfigureAwait(false) is not { } card)
        {
            return null;
        }

        var total = PriceOf(others[0].Item, others.Sum(other => other.Item.Price));
        return new Card(
            PriceCardSvg.Basket(idea.Caption, total, [.. others.Select(other => other.Card.Picture)], card, idea.Grounds),
            Words(card.Statement, string.Empty, total, times),
            $"{idea.Caption} ({string.Join(", ", others.Select(other => other.Card.Label))}): {total}. {card.Label}: {card.Statement}.");
    }

    private async Task<Card?> CountedAsync(PriceIdeaOptions idea, PricedItem first, CancellationToken cancellationToken) =>
        await CardItemAsync(idea.First, first, string.Empty, SmallSide, cancellationToken).ConfigureAwait(false) is { } card
        && await OthersAsync(idea, SmallSide, cancellationToken).ConfigureAwait(false) is { } others
            ? new Card(
                PriceCardSvg.Counted([card, .. others.Select(other => other.Card)], idea.Caption, idea.Grounds),
                text => text,
                $"{idea.Caption}. {string.Join(", ", others.Select(other => other.Card).Prepend(card).Select(item => $"{item.Label}: {item.Statement}"))}.")
            : null;

    private async Task<Card?> HeapAsync(PriceIdeaOptions idea, PricedItem first, PricedItem second, CancellationToken cancellationToken)
    {
        if (PriceIdeaCheck.Times(idea, first.Price, second.Price) is not { } times
            || times is < 2 or > LargestHeap
            || await CardItemAsync(idea.First, first, PriceOf(first, first.Price), HalfSide, cancellationToken).ConfigureAwait(false) is not { } firstCard
            || await CardItemAsync(idea.Second!, second, PriceOf(second, second.Price), HalfSide, cancellationToken).ConfigureAwait(false) is not { } secondCard)
        {
            return null;
        }

        return new Card(
            PriceCardSvg.Heap(firstCard, secondCard, (int)times, idea.Grounds),
            Words(firstCard.Statement, string.Empty, secondCard.Statement, times),
            $"One {firstCard.Label} for {firstCard.Statement}, or {(int)times} times {secondCard.Label} for {secondCard.Statement} each.");
    }

    /// <summary>Null when one of them is missing.</summary>
    private async Task<IReadOnlyList<(PricedItem Item, CardItem Card)>?> OthersAsync(PriceIdeaOptions idea, int side, CancellationToken cancellationToken)
    {
        var others = new List<(PricedItem Item, CardItem Card)>();
        foreach (var other in idea.Others)
        {
            if (await FindAsync(other, cancellationToken).ConfigureAwait(false) is not { } item
                || await CardItemAsync(other, item, string.Empty, side, cancellationToken).ConfigureAwait(false) is not { } card)
            {
                return null;
            }

            others.Add((item, card));
        }

        return others.Count > 0 ? others : null;
    }

    private async Task<Card?> YearRaceAsync(PriceIdeaOptions idea, PricedItem first, PricedItem second, CancellationToken cancellationToken)
    {
        if (await YearAsync(first, cancellationToken).ConfigureAwait(false) is not { } firstYear
            || await YearAsync(second, cancellationToken).ConfigureAwait(false) is not { } secondYear
            || PriceIdeaCheck.Times(idea, firstYear[^1] / firstYear[0], secondYear[^1] / secondYear[0]) is not { } times
            || await CardItemAsync(idea.First, first, ChangeOf(firstYear), SmallSide, cancellationToken).ConfigureAwait(false) is not { } firstCard
            || await CardItemAsync(idea.Second!, second, ChangeOf(secondYear), SmallSide, cancellationToken).ConfigureAwait(false) is not { } secondCard)
        {
            return null;
        }

        return new Card(
            PriceCardSvg.YearRace(firstCard, firstYear, secondCard, secondYear, Period, idea.Grounds),
            Words(firstCard.Statement, string.Empty, secondCard.Statement, times),
            $"{firstCard.Label} {firstCard.Statement}, {secondCard.Label} {secondCard.Statement} {Period}.");
    }

    private async Task<Card?> YearChangeAsync(PriceIdeaOptions idea, PricedItem item, CancellationToken cancellationToken)
    {
        if (await YearAsync(item, cancellationToken).ConfigureAwait(false) is not { } year
            || PriceIdeaCheck.Times(idea, year[^1], year[0]) is not { } times)
        {
            return null;
        }

        var statement = times >= TimesFrom ? "×" + times.ToString("0", CultureInfo.InvariantCulture) : ChangeOf(year);
        if (await CardItemAsync(idea.First, item, statement, ChangeSide, cancellationToken).ConfigureAwait(false) is not { } card)
        {
            return null;
        }

        var (start, price) = (PriceOf(item, year[0]), PriceOf(item, item.Price));
        return new Card(
            PriceCardSvg.YearChange(card, year, Period, idea.Grounds),
            Words(price, start, string.Empty, times),
            $"{card.Label}: {start} a year ago, {price} now.");
    }

    /// <summary>The closes of a year and the price now; null when the history is shorter or starts with a strange price.</summary>
    private async Task<IReadOnlyList<decimal>?> YearAsync(PricedItem item, CancellationToken cancellationToken)
    {
        var today = timeProvider.GetUtcNow().UtcDateTime.Date;
        var points = (await history.GetAsync(item.VariantIdentifier, null, today.AddDays(-365), today, PriceHistoryGranularity.Daily, cancellationToken).ConfigureAwait(false))?
            .Points.Where(point => !point.IsCarriedForward && point.PeriodStartUtc < today).ToList() ?? [];
        List<decimal> closes = [.. points.Select(point => point.Close)];
        return points.Count > 0 && points[0].PeriodStartUtc <= today.AddDays(-options.Value.YearDays) && PriceIdeaCheck.HasSoundStart(closes)
            ? [.. closes, item.Price]
            : null;
    }

    private async Task<CardItem?> CardItemAsync(PriceIdeaItemOptions idea, PricedItem item, string statement, int side, CancellationToken cancellationToken)
    {
        var hasPixels = options.Value.Games[idea.Game].HasPixelPictures;
        return await pictures.ReadAsync(item.ImageSourceUrl, hasPixels ? Math.Min(side, PixelSide) : side, hasPixels ? PriceCardSvg.LargestPixelStep : 0, cancellationToken).ConfigureAwait(false) is { } picture
            ? new CardItem(PriceCardSvg.Shorten(idea.Label.Length > 0 ? idea.Label : item.Name), idea.Statement.Length > 0 ? idea.Statement : statement, picture)
            : null;
    }

    private string PriceOf(PricedItem item, decimal price) => ShortPrice.Of(prices.FormatPrice(price, item.CurrencyCode));

    private static string ChangeOf(IReadOnlyList<decimal> year)
    {
        var change = (year[^1] / year[0] - 1) * 100;
        return (change < 0 ? "−" : "+") + Math.Abs(change).ToString("0", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>Puts the prices of the moment into the post and into our reply.</summary>
    private static Func<string, string> Words(string price, string start, string other, decimal times) => text => text
        .Replace("{price}", price, StringComparison.Ordinal)
        .Replace("{start}", start, StringComparison.Ordinal)
        .Replace("{other}", other, StringComparison.Ordinal)
        .Replace("{times}", TimesOf(times), StringComparison.Ordinal)
        .Replace("{count}", Math.Floor(times).ToString("#,0", CultureInfo.InvariantCulture), StringComparison.Ordinal);

    private static string TimesOf(decimal times) => times >= 1_000_000
        ? (times / 1_000_000).ToString("0.#", CultureInfo.InvariantCulture) + " million"
        : (times < 10 ? Math.Floor(times * 10) / 10 : Math.Floor(times)).ToString("#,0.#", CultureInfo.InvariantCulture);

    private sealed record Card(string Svg, Func<string, string> Words, string Description);
}
