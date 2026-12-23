using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>
/// Which rounds can be played. The first visitor of a day has the rounds of that day drawn from the prices of that moment;
/// while that is not possible, for example because prices are old, the newest stored round is played.
/// </summary>
public sealed partial class OnePriceIsALieRounds(
    IGameListQuery gameListQuery,
    ISaleCountsQuery saleCountsQuery,
    IOnePriceIsALieRoundStore store,
    ICachedQuery cachedQuery,
    IOptions<OnePriceIsALieOptions> options,
    TimeProvider timeProvider,
    ILogger<OnePriceIsALieRounds> logger)
{
    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(-options.Value.NewRoundsFromHourUtc));

    /// <summary>The first round of today, or the newest there is; null when there is none.</summary>
    public async Task<int?> GetDailyAsync(CancellationToken cancellationToken)
    {
        var first = DailyRounds.FirstOf(Today);
        var newest = await store.GetNewestIdentifiersAsync(1, cancellationToken);
        if (newest.Count > 0 && newest[0] >= first)
        {
            return first;
        }

        // Remembered, so that a day on which nothing can be drawn does not ask again for every visitor.
        var hasRounds = await cachedQuery.GetOrCreateAsync(
            $"OnePriceIsALieDraw:{first}",
            QueryCachePolicyNames.Tool,
            [],
            async token => new DrawResult(await DrawAsync(first, token)),
            cancellationToken);
        return hasRounds is { IsDrawn: true } ? first : newest.Count > 0 ? DailyRounds.FirstOf(DailyRounds.DayOf(newest[0])) : null;
    }

    /// <summary>The round after <paramref name="roundIdentifier"/>: the next of its day, then the first of the day before. Null after the oldest.</summary>
    public async Task<int?> GetNextAsync(int roundIdentifier, CancellationToken cancellationToken) =>
        DailyRounds.NextAfter(await store.GetNewestIdentifiersAsync(options.Value.MaximumRoundCount, cancellationToken), roundIdentifier);

    private async Task<bool> DrawAsync(int firstRoundIdentifier, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var calculatedSince = timeProvider.GetUtcNow().UtcDateTime.AddHours(-settings.MaximumPriceAgeHours);
        var released = await gameListQuery.GetAsync(cancellationToken);
        var candidates = new List<OnePriceIsALieCandidate>();
        foreach (var game in released.Games.Where(game => settings.Games.ContainsKey(game.Slug)))
        {
            var gameSettings = settings.Games[game.Slug];
            var prices = await saleCountsQuery.GetPricesAsync(game.Slug, gameSettings.MinimumPrice, gameSettings.MinimumMarketplaceCount, settings.MaximumItemsPerGame, calculatedSince, settings.MaximumNameLength, cancellationToken);
            var soldValues = await saleCountsQuery.GetSoldValuesAsync([.. prices.Keys], gameSettings.SaleSourceName, Today.AddDays(-settings.SaleDayCount), Today, cancellationToken);
            var known = soldValues
                .Where(sold => IsTrue(prices[sold.Key], sold.Value.AveragePrice, settings.MaximumDistanceFromSales))
                .OrderByDescending(sold => sold.Value.TotalValue)
                .ThenBy(sold => sold.Key)
                .Take(settings.KnownItemsPerGame)
                .Select(sold => new OnePriceIsALieCandidate(sold.Key, game.Slug, prices[sold.Key]))
                .ToList();
            if (known.Count < settings.KnownItemsPerGame)
            {
                LogFewItems(game.Slug, known.Count);
            }

            candidates.AddRange(known);
        }

        var rounds = OnePriceIsALieDrawing.Draw(candidates, (ulong)firstRoundIdentifier, settings.RoundsPerDay, settings.QuestionCount, settings.ChoiceCount, settings.FirstLieFactor, settings.LastLieFactor, settings.MaximumLiesPerGame);
        if (rounds.Count == 0)
        {
            LogNothingDrawn(candidates.Count);
            return false;
        }

        var items = rounds.SelectMany((round, number) => round.SelectMany((question, position) => question.Select((draw, slot) => new OnePriceIsALieItem
        {
            RoundIdentifier = firstRoundIdentifier + number,
            Position = (short)position,
            Slot = (short)slot,
            VariantIdentifier = draw.Candidate.VariantIdentifier,
            Price = draw.Candidate.Price,
            ShownPrice = draw.ShownPrice,
        }))).ToList();
        return await store.TryAddAsync(items, cancellationToken) || (await store.GetNewestIdentifiersAsync(1, cancellationToken)) is [var newest] && newest >= firstRoundIdentifier;
    }

    /// <summary>Whether a price is near what buyers really paid.</summary>
    private static bool IsTrue(decimal price, decimal averageSale, decimal maximumDistance) =>
        price <= averageSale * maximumDistance && averageSale <= price * maximumDistance;

    private sealed record DrawResult(bool IsDrawn);

    [LoggerMessage(Level = LogLevel.Warning, Message = "One price is a lie knows only {ItemCount} items of {GameSlug} with a fresh price near its sales.")]
    private partial void LogFewItems(string gameSlug, int itemCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No round of One price is a lie could be drawn from {ItemCount} items.")]
    private partial void LogNothingDrawn(int itemCount);
}
