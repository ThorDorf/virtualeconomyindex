using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>Reads the items and prices of a day and draws the round from them. The page and its sitemap entry share it.</summary>
public sealed class HigherOrLowerRoundReader(
    IHigherOrLowerItemsQuery itemsQuery,
    IOptions<HigherOrLowerOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>The newest day that is over and whose closing prices the daily rollup has finished.</summary>
    public DateOnly NewestPriceDate =>
        DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(-options.Value.NewPricesFromHourUtc)).AddDays(-1);

    /// <summary>The oldest day whose closing prices a round may use.</summary>
    public DateOnly OldestPriceDate => NewestPriceDate.AddDays(1 - options.Value.MaximumPriceAgeDays);

    /// <summary>
    /// The day after <see cref="NewestPriceDate"/>. While no finished day has enough prices, its round is played on the prices
    /// of its first hour with enough items, so the first round does not wait for the end of a day.
    /// </summary>
    public DateOnly FirstRoundDate => NewestPriceDate.AddDays(1);

    /// <summary>
    /// Draws a round of the items of <paramref name="gameSlug"/> on the prices of <paramref name="priceDate"/>, or of the newest day with prices when it is null.
    /// <paramref name="freeGameNumber"/> null is the daily round, the same for everybody. Null when the day has too few items, and for
    /// <see cref="FirstRoundDate"/> as soon as a finished day has a round.
    /// </summary>
    public async Task<HigherOrLowerDrawnRound?> ReadAsync(string gameSlug, DateOnly? priceDate, int? freeGameNumber, CancellationToken cancellationToken)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var firstRoundDate = FirstRoundDate;
        if (priceDate is { } day && day != firstRoundDate)
        {
            return Draw(await itemsQuery.GetAsync(CreateRequest(gameSlug, game, day, day), cancellationToken), freeGameNumber, hasClosingPrices: true);
        }

        var finished = await itemsQuery.GetAsync(CreateRequest(gameSlug, game, OldestPriceDate, NewestPriceDate), cancellationToken);
        if (Draw(finished, freeGameNumber, hasClosingPrices: true) is { } round)
        {
            return priceDate is null ? round : null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var first = await itemsQuery.GetOfFirstHourAsync(
            CreateRequest(gameSlug, game, firstRoundDate, firstRoundDate),
            new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc),
            game.FirstRoundMinimumItemCount,
            cancellationToken);
        return Draw(first, freeGameNumber, hasClosingPrices: false);
    }

    /// <summary>The items a round on the closing prices of <paramref name="priceDate"/> is drawn from; empty without such prices.</summary>
    public async Task<IReadOnlyList<HigherOrLowerItemReadModel>> ReadItemsAsync(string gameSlug, DateOnly priceDate, CancellationToken cancellationToken) =>
        options.Value.Games.TryGetValue(gameSlug, out var game)
            ? (await itemsQuery.GetAsync(CreateRequest(gameSlug, game, priceDate, priceDate), cancellationToken))?.Items ?? []
            : [];

    private static HigherOrLowerItemsRequest CreateRequest(string gameSlug, HigherOrLowerGameOptions game, DateOnly oldest, DateOnly newest) => new(
        gameSlug,
        oldest,
        newest,
        game.MinimumPrice,
        game.MinimumMarketplaceCount,
        game.MinimumQuantity,
        game.MaximumItemCount,
        game.RequiresPicture,
        game.TradeSourceNames.Count == 0 ? null : new HigherOrLowerTradesRequest([.. game.TradeSourceNames], game.TradeDayCount, game.MinimumTradesPerDay));

    private HigherOrLowerDrawnRound? Draw(HigherOrLowerItemsReadModel? read, int? freeGameNumber, bool hasClosingPrices)
    {
        if (read is null)
        {
            return null;
        }

        var settings = options.Value;
        var items = HigherOrLowerRound.Draw(
            read.Items,
            HigherOrLowerRound.CreateSeed(read.PriceDate, freeGameNumber ?? 0),
            settings.QuestionCount,
            settings.Difficulty);
        return items.Count <= settings.QuestionCount ? null : new HigherOrLowerDrawnRound(read.PriceDate, items, hasClosingPrices);
    }
}
