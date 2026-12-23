using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>One answer: the purchase, the latest price, every day between them and the calculated result.</summary>
/// <param name="ItemName">The item with its variant, such as <c>AK-47 | Redline, Field-Tested</c>.</param>
/// <param name="ImageKey">The picture address of the item, or null.</param>
/// <param name="ItemUrl">The item page, or null while that page is hidden.</param>
/// <param name="Address">The address of this answer, relative to the tool page: the query string.</param>
/// <param name="AmountCents">The amount spent.</param>
/// <param name="Days">The days from the purchase to the latest price, oldest first; at least two.</param>
/// <param name="Result">The result at the latest price.</param>
public sealed record WhatIfPurchaseOutcome(
    string ItemName,
    string? ImageKey,
    string? ItemUrl,
    string Address,
    long AmountCents,
    IReadOnlyList<PurchaseHistoryDayReadModel> Days,
    WhatIfPurchaseResult Result)
{
    /// <summary>The item without its variant, for a card that names the variant on a line of its own.</summary>
    public string? CardName { get; init; }

    /// <summary>The variant of the item, or null when it has only one.</summary>
    public string? VariantLabel { get; init; }

    public PurchaseHistoryDayReadModel Purchase => Days[0];

    public PurchaseHistoryDayReadModel Latest => Days[^1];

    /// <summary>What the purchase was worth on a day, in dollars.</summary>
    public decimal WorthOn(PurchaseHistoryDayReadModel day) => Result.Quantity * day.Close;
}
