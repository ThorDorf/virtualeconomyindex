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
    /// Draws a round on the prices of <paramref name="priceDate"/>, or of the newest day with prices when it is null.
    /// <paramref name="freeGameNumber"/> null is the daily round. Null when the day has too few items, and for
    /// <see cref="FirstRoundDate"/> as soon as a finished day has a round.
    /// </summary>
    public async Task<HigherOrLowerDrawnRound?> ReadAsync(DateOnly? priceDate, int? freeGameNumber, CancellationToken cancellationToken)
    {
        var firstRoundDate = FirstRoundDate;
        if (priceDate is { } day && day != firstRoundDate)
        {
            return Draw(await itemsQuery.GetAsync(CreateRequest(day, day), cancellationToken), freeGameNumber, hasClosingPrices: true);
        }

        var finished = await itemsQuery.GetAsync(CreateRequest(OldestPriceDate, NewestPriceDate), cancellationToken);
        if (Draw(finished, freeGameNumber, hasClosingPrices: true) is { } round)
        {
            return priceDate is null ? round : null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var first = await itemsQuery.GetOfFirstHourAsync(
            CreateRequest(firstRoundDate, firstRoundDate),
            new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc),
            options.Value.FirstRoundMinimumItemCount,
            cancellationToken);
        return Draw(first, freeGameNumber, hasClosingPrices: false);
    }

    private HigherOrLowerItemsRequest CreateRequest(DateOnly oldest, DateOnly newest)
    {
        var settings = options.Value;
        return new HigherOrLowerItemsRequest(
            settings.GameSlug,
            oldest,
            newest,
            settings.MinimumPrice,
            settings.MinimumMarketplaceCount,
            settings.MinimumQuantity,
            settings.MaximumItemCount);
    }

    private HigherOrLowerDrawnRound? Draw(HigherOrLowerItemsReadModel? read, int? freeGameNumber, bool hasClosingPrices)
    {
        if (read is null)
        {
            return null;
        }

        var settings = options.Value;
        var questionCount = freeGameNumber is null ? settings.DailyQuestionCount : settings.FreePlayQuestionCount;
        var items = HigherOrLowerRound.Draw(
            read.Items,
            HigherOrLowerRound.CreateSeed(read.PriceDate, freeGameNumber ?? 0),
            questionCount,
            settings.MinimumPriceDifferencePercent,
            settings.MaximumPriceRatio);

        // The daily round always has its full length; a free game may be shorter.
        var minimumItemCount = freeGameNumber is null ? questionCount + 1 : 2;
        return items.Count < minimumItemCount ? null : new HigherOrLowerDrawnRound(read.PriceDate, items, hasClosingPrices);
    }
}
