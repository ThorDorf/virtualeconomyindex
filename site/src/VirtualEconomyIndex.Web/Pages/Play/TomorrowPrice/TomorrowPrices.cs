using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.PriceGuess;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>
/// The question after a daily round and its answer the next day. The question of a day is the same for everybody who played the
/// same game. The guess stays in the browser: the browser asks for the answer with the item, the day and what it said.
/// </summary>
public sealed class TomorrowPrices(
    HigherOrLowerRoundReader roundReader,
    IDailyClosesQuery closesQuery,
    ICachedQuery cachedQuery,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    IItemPictureEdges pictureEdges,
    IOptions<TomorrowPriceOptions> options,
    IOptions<HigherOrLowerOptions> gameOptions)
{
    private const int PictureSize = 512;

    /// <summary>The day whose rounds are played now.</summary>
    public DateOnly Today => roundReader.FirstRoundDate;

    /// <summary>When the rounds of the day after <see cref="Today"/> start.</summary>
    public DateTime NextRoundAtUtc => Today.AddDays(1).ToDateTime(new TimeOnly(gameOptions.Value.NewPricesFromHourUtc, 0), DateTimeKind.Utc);

    /// <summary>What a finished round counts for, or null when it is older than yesterday.</summary>
    /// <param name="game">The <see cref="DailyGame.Key"/> of the game.</param>
    /// <param name="roundDay">The day the round was new; for the newest round there is, use <see cref="Today"/>. Yesterday counts for a visitor who played past the hour of the new round.</param>
    /// <param name="gameSlug">The economy whose item is asked for, or null after a round with items of several.</param>
    /// <param name="playedVariantIdentifiers">The items of the round, whose prices the visitor has just seen.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<DailyRound?> GetRoundAsync(string game, DateOnly roundDay, string? gameSlug, IReadOnlyCollection<int> playedVariantIdentifiers, CancellationToken cancellationToken) =>
        roundDay == Today ? new DailyRound(game, roundDay, NextRoundAtUtc, await GetQuestionAsync(gameSlug, playedVariantIdentifiers, cancellationToken))
        : roundDay == Today.AddDays(-1) ? new DailyRound(game, roundDay, NextRoundAtUtc, null)
        : null;

    /// <summary>The question of today after a round on the newest closing prices; null when no item fits.</summary>
    /// <param name="gameSlug">The game played, or null after a round with items of several games.</param>
    /// <param name="playedVariantIdentifiers">The items of the round, whose prices the visitor has just seen.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<TomorrowPriceQuestion?> GetQuestionAsync(string? gameSlug, IReadOnlyCollection<int> playedVariantIdentifiers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(playedVariantIdentifiers);
        var slug = gameSlug ?? options.Value.DefaultGameSlug;
        var priceDate = roundReader.NewestPriceDate;
        var items = await roundReader.ReadItemsAsync(slug, priceDate, cancellationToken);
        var liveliest = await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"TomorrowPrice:{slug}:{priceDate:yyyyMMdd}"),
            QueryCachePolicyNames.Tool,
            [],
            async token => new Liveliest(FindLiveliest(
                [.. items.Where(item => !string.IsNullOrEmpty(item.ImageSourceUrl)).Select(item => item.VariantIdentifier)],
                await closesQuery.GetAsync([.. items.Select(item => item.VariantIdentifier)], priceDate.AddDays(-options.Value.MovementDays), priceDate, token),
                options.Value)),
            cancellationToken);
        var candidates = liveliest?.VariantIdentifiers.Except(playedVariantIdentifiers).ToList() ?? [];
        if (candidates.Count == 0)
        {
            return null;
        }

        var chosen = candidates[priceDate.DayNumber % candidates.Count];
        return items.FirstOrDefault(item => item.VariantIdentifier == chosen) is { } item ? CreateQuestion(PathOf(slug), item, priceDate) : null;
    }

    /// <summary>The question about an item on its own page, or null when its price hardly moves, jumps too far or has no newest close.</summary>
    /// <param name="item">The item with the price its page shows, which is the price asked about.</param>
    /// <param name="answerPath">The address that gives the answer.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<TomorrowPriceQuestion?> GetQuestionOfAsync(HigherOrLowerItemReadModel item, string answerPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        var priceDate = roundReader.NewestPriceDate;
        var closes = await closesQuery.GetAsync([item.VariantIdentifier], priceDate.AddDays(-options.Value.MovementDays), priceDate, cancellationToken);
        if (closes.Count < 2 || closes[^1].Date != priceDate)
        {
            return null;
        }

        var moves = closes.Zip(closes.Skip(1), (before, after) => Math.Abs(after.Price - before.Price) / before.Price * 100m).ToList();
        var sinceClose = Math.Abs(item.ClosePrice - closes[^1].Price) / closes[^1].Price * 100m;
        return item.ClosePrice <= 0m || sinceClose > options.Value.MaximumMovePercent || moves.Max() > options.Value.MaximumMovePercent || moves.Count(move => move >= options.Value.MinimumMovePercent) < options.Value.MinimumMoveCountOfItem
            ? null
            : CreateQuestion(answerPath, item, priceDate);
    }

    /// <summary>The answer to a guess on the page of an item, or null while the next price is not there or when the day is unknown.</summary>
    /// <param name="item">The item with the price the visitor was asked about, or 0 for a guess about the close of <paramref name="priceDate"/>.</param>
    /// <param name="answerPath">The address that gives the answer.</param>
    /// <param name="priceDate">The day before the day of the guess.</param>
    /// <param name="saidMore">What the visitor said.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<TomorrowPriceAnswer?> GetAnswerOfAsync(HigherOrLowerItemReadModel item, string answerPath, DateOnly priceDate, bool saidMore, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        return IsKnownDay(priceDate)
            && await closesQuery.GetAsync([item.VariantIdentifier], priceDate, priceDate, cancellationToken) is { Count: 1 } closes
            ? await AnswerAsync(item.ClosePrice > 0m ? CreateQuestion(answerPath, item, priceDate) with { PriceSeenOn = priceDate.AddDays(1) } : CreateQuestion(answerPath, item with { ClosePrice = closes[0].Price }, priceDate), saidMore, cancellationToken)
            : null;
    }

    /// <summary>The answer to a guess, or null while the next price is not there, or when the item or the day is unknown.</summary>
    public async Task<TomorrowPriceAnswer?> GetAnswerAsync(string gameSlug, int variantIdentifier, DateOnly priceDate, bool saidMore, CancellationToken cancellationToken)
    {
        if (!IsKnownDay(priceDate))
        {
            return null;
        }

        var items = await roundReader.ReadItemsAsync(gameSlug, priceDate, cancellationToken);
        return items.FirstOrDefault(candidate => candidate.VariantIdentifier == variantIdentifier) is { } item
            ? await AnswerAsync(CreateQuestion(PathOf(gameSlug), item, priceDate), saidMore, cancellationToken)
            : null;
    }

    /// <summary>A day whose prices are still kept and whose next day may be over.</summary>
    private bool IsKnownDay(DateOnly priceDate) => priceDate >= roundReader.OldestPriceDate && priceDate < roundReader.NewestPriceDate;

    private string PathOf(string gameSlug) => HigherOrLowerPaths.For(gameSlug, gameOptions.Value.GameSlug);

    private async Task<TomorrowPriceAnswer?> AnswerAsync(TomorrowPriceQuestion question, bool saidMore, CancellationToken cancellationToken)
    {
        var lastDate = question.PriceDate.AddDays(options.Value.MaximumDaysToAnswer);
        var closes = await closesQuery.GetAsync(
            [question.Item.VariantIdentifier],
            question.PriceDate.AddDays(1),
            lastDate < roundReader.NewestPriceDate ? lastDate : roundReader.NewestPriceDate,
            cancellationToken);
        if (closes.Count == 0)
        {
            return null;
        }

        var next = closes[0].Price;
        var nextText = displayFormatter.FormatPrice(next);

        // What the visitor reads decides: two prices that print the same are the same.
        return new TomorrowPriceAnswer(question, saidMore, nextText, nextText == question.PriceText ? null : next > question.Item.ClosePrice == saidMore);
    }

    /// <summary>
    /// The variants whose price moved on the most days, in an order that has nothing to do with their price. One jump above the
    /// maximum leaves an item out. While there is no history yet, every item counts the same and the first ones are taken.
    /// </summary>
    public static IReadOnlyList<int> FindLiveliest(IReadOnlyList<int> variantIdentifiers, IReadOnlyList<DailyCloseReadModel> closes, TomorrowPriceOptions options)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        ArgumentNullException.ThrowIfNull(closes);
        ArgumentNullException.ThrowIfNull(options);
        var closesOf = closes.ToLookup(close => close.VariantIdentifier, close => close.Price);
        return
        [
            .. variantIdentifiers
                .Select(identifier =>
                {
                    var prices = closesOf[identifier].ToList();
                    return (Identifier: identifier, Moves: prices.Zip(prices.Skip(1), (before, after) => Math.Abs(after - before) / before * 100m).ToList());
                })
                .Where(item => item.Moves.All(move => move <= options.MaximumMovePercent))
                .OrderByDescending(item => item.Moves.Count(move => move >= options.MinimumMovePercent))
                .Take(options.LiveliestItemCount)
                .Select(item => item.Identifier)
                .OrderBy(identifier => (uint)identifier * 2654435761u),
        ];
    }

    private TomorrowPriceQuestion CreateQuestion(string answerPath, HigherOrLowerItemReadModel item, DateOnly priceDate) => new(
        item,
        priceDate,
        answerPath,
        new HigherOrLowerPicture(item.ImageSourceUrl, pictureEdges.GetBox(item.ImageSourceUrl).ToViewBox(PictureSize), PictureSize, PicturesHaveBackground(answerPath)),
        pictureColour.GetHueStep(item.ImageSourceUrl) ?? item.VariantIdentifier % ItemTintColour.HueCount,
        displayFormatter.FormatPrice(item.ClosePrice));

    private bool PicturesHaveBackground(string answerPath) =>
        gameOptions.Value.Games.Any(game => game.Value.PicturesHaveBackground && (answerPath == PathOf(game.Key) || answerPath.StartsWith(PriceGuessPaths.OfGame(game.Key), StringComparison.Ordinal)));

    private sealed record Liveliest(IReadOnlyList<int> VariantIdentifiers);
}
