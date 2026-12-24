using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>The days an item can be bought on, without the prices that are most likely wrong.</summary>
public sealed class WhatIfPurchaseDays(IPurchaseHistoryQuery purchaseHistoryQuery, IOptions<WhatIfPurchaseOptions> options)
{
    /// <summary>
    /// The days of a version, oldest first. The daily closes repeat the last known price for ever, so without a current price their
    /// end is not today's (PROD-5) and there are none.
    /// </summary>
    public async Task<IReadOnlyList<PurchaseHistoryDayReadModel>> GetAsync(
        ItemPageReadModel item, ItemPageVariantReadModel variant, DateOnly firstDay, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(variant);
        if (variant.ReferencePrice is null)
        {
            return [];
        }

        // A jump on the last day may be one odd listing: nothing is worth that until a second day confirms it.
        var days = await purchaseHistoryQuery.GetAsync(item.Game.Identifier, variant.Identifier, firstDay, cancellationToken);
        return days.Count > 2 && IsJump(days[^2].Close, days[^1].Close) ? [.. days.SkipLast(1)] : days;
    }

    /// <summary>
    /// The day a tool opens with: the first one after the last jump that is too large for one day. Such a jump is a wrong price
    /// far more often than a real one, and no example should rest on it.
    /// </summary>
    public DateOnly ClearStart(IReadOnlyList<PurchaseHistoryDayReadModel> days)
    {
        ArgumentNullException.ThrowIfNull(days);
        for (var index = days.Count - 1; index > 0; index--)
        {
            if (IsJump(days[index - 1].Close, days[index].Close))
            {
                return days[index].Date;
            }
        }

        return days[0].Date;
    }

    /// <summary>Whether a price moved further in one day than the configured limit.</summary>
    private bool IsJump(decimal before, decimal after)
    {
        var limit = 1m + (options.Value.MaximumDailyChangePercent / 100m);
        return after > before * limit || before > after * limit;
    }
}
