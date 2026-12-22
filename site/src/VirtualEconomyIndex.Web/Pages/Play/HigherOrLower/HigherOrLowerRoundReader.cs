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
    /// Draws a round on the prices of <paramref name="priceDate"/>, or of the newest day with prices when it is null.
    /// <paramref name="freeGameNumber"/> null is the daily round. Null when the day has too few items.
    /// </summary>
    public async Task<HigherOrLowerDrawnRound?> ReadAsync(DateOnly? priceDate, int? freeGameNumber, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var read = await itemsQuery.GetAsync(
            new HigherOrLowerItemsRequest(
                settings.GameSlug,
                priceDate ?? OldestPriceDate,
                priceDate ?? NewestPriceDate,
                settings.MinimumPrice,
                settings.MinimumMarketplaceCount,
                settings.MinimumQuantity,
                settings.MaximumItemCount),
            cancellationToken);
        if (read is null)
        {
            return null;
        }

        var questionCount = freeGameNumber is null ? settings.DailyQuestionCount : settings.FreePlayQuestionCount;
        var items = HigherOrLowerRound.Draw(
            read.Items,
            HigherOrLowerRound.CreateSeed(read.PriceDate, freeGameNumber ?? 0),
            questionCount,
            settings.MinimumPriceDifferencePercent,
            settings.MaximumPriceRatio);

        // The daily round always has its full length; a free game may be shorter.
        var minimumItemCount = freeGameNumber is null ? questionCount + 1 : 2;
        return items.Count < minimumItemCount ? null : new HigherOrLowerDrawnRound(read.PriceDate, items);
    }
}
