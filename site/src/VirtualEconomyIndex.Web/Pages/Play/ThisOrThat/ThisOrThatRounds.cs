using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;

/// <summary>
/// Which rounds can be played. The first visitor of a day has the rounds of that day drawn; while that is not possible, for
/// example because sales are missing, the newest stored round is played.
/// </summary>
public sealed partial class ThisOrThatRounds(
    IGameListQuery gameListQuery,
    ISaleCountsQuery saleCountsQuery,
    IThisOrThatRoundStore store,
    ICachedQuery cachedQuery,
    IOptions<ThisOrThatOptions> options,
    TimeProvider timeProvider,
    ILogger<ThisOrThatRounds> logger)
{
    /// <summary>A round identifier is the day, such as 20261223, followed by two digits with the number of the round on that day.</summary>
    private const int RoundsPerDayFactor = 100;

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(-options.Value.NewRoundsFromHourUtc));

    /// <summary>The day a round was drawn.</summary>
    public static DateOnly DayOf(int roundIdentifier)
    {
        var day = roundIdentifier / RoundsPerDayFactor;
        return new DateOnly(day / 10000, day / 100 % 100, day % 100);
    }

    /// <summary>The first round of today, or the newest there is; null when there is none.</summary>
    public async Task<int?> GetDailyAsync(CancellationToken cancellationToken)
    {
        var first = FirstOfDay(Today);
        var newest = await store.GetNewestIdentifiersAsync(1, cancellationToken);
        if (newest.Count > 0 && newest[0] >= first)
        {
            return first;
        }

        // Remembered, so that a day on which nothing can be drawn does not ask again for every visitor.
        var hasRounds = await cachedQuery.GetOrCreateAsync(
            $"ThisOrThatDraw:{first}",
            QueryCachePolicyNames.Tool,
            [],
            async token => new DrawResult(await DrawAsync(first, token)),
            cancellationToken);
        return hasRounds is { IsDrawn: true } ? first : newest.Count > 0 ? FirstOfDay(DayOf(newest[0])) : null;
    }

    /// <summary>The round after <paramref name="roundIdentifier"/>: the next of its day, then the first of the day before. Null after the oldest.</summary>
    public async Task<int?> GetNextAsync(int roundIdentifier, CancellationToken cancellationToken)
    {
        var known = await store.GetNewestIdentifiersAsync(options.Value.MaximumRoundCount, cancellationToken);
        if (known.Contains(roundIdentifier + 1))
        {
            return roundIdentifier + 1;
        }

        var earlier = known.Where(identifier => identifier / RoundsPerDayFactor < roundIdentifier / RoundsPerDayFactor).ToList();
        return earlier.Count == 0 ? null : earlier.Where(identifier => identifier / RoundsPerDayFactor == earlier[0] / RoundsPerDayFactor).Min();
    }

    private static int FirstOfDay(DateOnly day) => (((day.Year * 10000) + (day.Month * 100) + day.Day) * RoundsPerDayFactor) + 1;

    private async Task<bool> DrawAsync(int firstRoundIdentifier, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var today = Today;
        var oldestSale = today.AddDays(-settings.MaximumSaleAgeDays);
        var released = await gameListQuery.GetAsync(cancellationToken);
        var pricesOfGames = new List<(string GameSlug, IReadOnlyDictionary<int, decimal> Prices)>();
        var salesUntil = today.AddDays(-1);
        foreach (var game in released.Games.Where(game => settings.Games.ContainsKey(game.Slug)))
        {
            var gameSettings = settings.Games[game.Slug];
            var prices = await saleCountsQuery.GetPricesAsync(game.Slug, gameSettings.MinimumPrice, gameSettings.MinimumMarketplaceCount, settings.MaximumItemsPerGame, cancellationToken);

            // The sales of each item are fetched on another day. Those of both items of a pair are counted over the same days:
            // up to the newest day that is known of enough items of every game.
            var newestSales = await saleCountsQuery.GetNewestSaleDatesAsync([.. prices.Keys], settings.SaleSourceName, oldestSale, cancellationToken);
            var known = newestSales.Values.OrderDescending().Skip(settings.MinimumItemsWithSales - 1).Take(1).ToList();
            if (known.Count == 0)
            {
                LogGameLeftOut(game.Slug, newestSales.Count);
                continue;
            }

            salesUntil = known[0] < salesUntil ? known[0] : salesUntil;
            pricesOfGames.Add((game.Slug, prices));
        }

        var candidates = new List<ThisOrThatCandidate>();
        foreach (var (gameSlug, prices) in pricesOfGames)
        {
            var newestSales = await saleCountsQuery.GetNewestSaleDatesAsync([.. prices.Keys], settings.SaleSourceName, salesUntil, cancellationToken);
            var saleCounts = await saleCountsQuery.GetSaleCountsAsync([.. newestSales.Keys], settings.SaleSourceName, salesUntil.AddDays(1 - settings.SaleDayCount), salesUntil, cancellationToken);
            candidates.AddRange(saleCounts
                .Where(sold => sold.Value >= settings.MinimumSaleCount)
                .Select(sold => new ThisOrThatCandidate(sold.Key, gameSlug, prices[sold.Key], sold.Value)));
        }

        var rounds = ThisOrThatPairing.Draw(candidates, (ulong)firstRoundIdentifier, settings.RoundsPerDay, settings.QuestionCount, settings.MaximumPriceRatio, settings.MinimumSaleCountRatio, settings.MaximumSaleCountRatio);
        if (rounds.Count == 0)
        {
            LogNothingDrawn(candidates.Count);
            return false;
        }

        var pairs = rounds.SelectMany((round, number) => round.Select((pair, position) => new ThisOrThatPair
        {
            RoundIdentifier = firstRoundIdentifier + number,
            Position = (short)position,
            FirstVariantIdentifier = pair.First.VariantIdentifier,
            SecondVariantIdentifier = pair.Second.VariantIdentifier,
            FirstPrice = pair.First.Price,
            SecondPrice = pair.Second.Price,
            FirstSaleCount = pair.First.SaleCount,
            SecondSaleCount = pair.Second.SaleCount,
            SalesUntil = salesUntil,
        })).ToList();
        return await store.TryAddAsync(pairs, cancellationToken) || (await store.GetNewestIdentifiersAsync(1, cancellationToken)) is [var newest] && newest >= firstRoundIdentifier;
    }

    private sealed record DrawResult(bool IsDrawn);

    [LoggerMessage(Level = LogLevel.Warning, Message = "This or that is drawn without {GameSlug}: only {ItemCount} of its items have sales.")]
    private partial void LogGameLeftOut(string gameSlug, int itemCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No round of This or that could be drawn from {ItemCount} items.")]
    private partial void LogNothingDrawn(int itemCount);
}
