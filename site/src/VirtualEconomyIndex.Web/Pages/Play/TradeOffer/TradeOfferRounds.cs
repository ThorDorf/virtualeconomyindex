using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

/// <summary>
/// Which rounds can be played. The first visitor of a day has the rounds of that day drawn from the prices of that moment;
/// while that is not possible, for example because prices are old, the newest stored round is played.
/// </summary>
public sealed partial class TradeOfferRounds(
    IGameListQuery gameListQuery,
    KnownItemPrices knownItemPrices,
    ITradeOfferRoundStore store,
    ICachedQuery cachedQuery,
    IOptions<TradeOfferOptions> options,
    TimeProvider timeProvider,
    ILogger<TradeOfferRounds> logger)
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
            $"TradeOfferDraw:{first}",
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
        var candidates = new List<TradeOfferCandidate>();
        foreach (var game in released.Games.Where(game => settings.Games.ContainsKey(game.Slug)))
        {
            var gameSettings = settings.Games[game.Slug];
            var known = await knownItemPrices.GetAsync(
                new KnownItemPricesRequest(
                    game.Slug,
                    gameSettings.SaleSourceName,
                    gameSettings.MinimumPrice,
                    gameSettings.MinimumMarketplaceCount,
                    settings.MaximumItemsPerGame,
                    settings.KnownItemsPerGame,
                    settings.MaximumNameLength,
                    calculatedSince,
                    Today.AddDays(-settings.SaleDayCount),
                    Today,
                    settings.MaximumDistanceFromSales),
                cancellationToken);
            if (known.Count < settings.KnownItemsPerGame)
            {
                LogFewItems(game.Slug, known.Count);
            }

            candidates.AddRange(known.Select(item => new TradeOfferCandidate(item.VariantIdentifier, item.Price)));
        }

        var rounds = TradeOfferDrawing.Draw(candidates, (ulong)firstRoundIdentifier, settings);
        if (rounds.Count == 0)
        {
            LogNothingDrawn(candidates.Count);
            return false;
        }

        var items = rounds.SelectMany((round, number) => round.SelectMany((offer, position) =>
            Side(offer.Given, isReceived: false).Concat(Side(offer.Received, isReceived: true)).Select(item =>
            {
                item.RoundIdentifier = firstRoundIdentifier + number;
                item.Position = (short)position;
                return item;
            }))).ToList();
        return await store.TryAddAsync(items, cancellationToken) || (await store.GetNewestIdentifiersAsync(1, cancellationToken)) is [var newest] && newest >= firstRoundIdentifier;

        static IEnumerable<TradeOfferItem> Side(IReadOnlyList<TradeOfferCandidate> side, bool isReceived) =>
            side.Select((candidate, slot) => new TradeOfferItem { IsReceived = isReceived, Slot = (short)slot, VariantIdentifier = candidate.VariantIdentifier, Price = candidate.Price });
    }

    private sealed record DrawResult(bool IsDrawn);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Trade offer knows only {ItemCount} items of {GameSlug} with a fresh price near its sales.")]
    private partial void LogFewItems(string gameSlug, int itemCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No round of Trade offer could be drawn from {ItemCount} items.")]
    private partial void LogNothingDrawn(int itemCount);
}
