namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>What <see cref="ReferencePriceJob"/> saves between the steps of one run (fixed when the run starts, except the position and counts).</summary>
/// <param name="CalculatedAtUtc">The time of the run, whole seconds: the calculation time and <c>calculated_at_utc</c> of every row it writes.</param>
/// <param name="IsFullRun">True: every variant with a summary is recomputed.</param>
/// <param name="ChangedSinceUtc">For a run that is not full: summaries changed or seen at or after this time select a variant.</param>
/// <param name="LastVariantIdentifier">The last variant written; the next batch starts after it.</param>
/// <param name="RecomputedCount">Variants recomputed so far in this run.</param>
/// <param name="IsFirstRunOfRule">True: our own earlier prices were not yet compared with this version of the price rule.</param>
/// <param name="IsFirstRunOfSales">True: our own earlier prices were not yet compared with what players paid.</param>
/// <param name="IsFirstRunOfFarOffers">True: our own earlier prices of items that still have the price of an offer were not yet compared with what players paid.</param>
public sealed record ReferencePriceJobState(
    DateTime CalculatedAtUtc,
    bool IsFullRun,
    DateTime? ChangedSinceUtc,
    int LastVariantIdentifier,
    int RecomputedCount,
    bool IsFirstRunOfRule = false,
    bool IsFirstRunOfSales = false,
    bool IsFirstRunOfFarOffers = false);
