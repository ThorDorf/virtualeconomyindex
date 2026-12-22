using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>One answer: the purchase, the latest price, every day between them and the calculated result.</summary>
/// <param name="ItemName">The item with its variant, such as <c>AK-47 | Redline, Field-Tested</c>.</param>
/// <param name="ItemUrl">The item page, or null while that page is hidden.</param>
/// <param name="Address">The address of this answer, relative to the tool page: the query string.</param>
/// <param name="AmountCents">The amount spent.</param>
/// <param name="Days">The days from the purchase to the latest price, oldest first; at least two.</param>
/// <param name="Result">The result at the latest price.</param>
public sealed record WhatIfPurchaseOutcome(
    string ItemName,
    string? ItemUrl,
    string Address,
    long AmountCents,
    IReadOnlyList<PurchaseHistoryDayReadModel> Days,
    WhatIfPurchaseResult Result)
{
    public PurchaseHistoryDayReadModel Purchase => Days[0];

    public PurchaseHistoryDayReadModel Latest => Days[^1];

    /// <summary>
    /// True when one price is a reconstructed sale price and the other our own reference price of current offers. The two are
    /// measured differently, so part of the change can come from that.
    /// </summary>
    public bool HasMixedPrices => Purchase.IsReconstructed != Latest.IsReconstructed;
}
