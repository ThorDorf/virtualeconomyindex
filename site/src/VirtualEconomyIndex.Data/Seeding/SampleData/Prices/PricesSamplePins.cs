namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// The values the read-model tests assert (the "well-known sample entities" of docs/tasks/DAT-data-platform.md). They are
/// applied after generation and override it. Marketplace identifiers are 1 Skinport, 2 Waxpeer, 3 BitSkins, 4 Steam Community Market.
/// </summary>
internal static class PricesSamplePins
{
    public const string PinnedItemSlug = "ak-47-redline";

    public const string PinnedVariantSlug = "field-tested";

    public const string CaseItemSlug = "kilowatt-case";

    public const string CaseKeyItemSlug = "kilowatt-case-key";

    public const string StandardVariantSlug = "standard";

    /// <summary>Reference price of the pinned variant's hourly bucket 24 hours before the anchor hour.</summary>
    public const decimal PinnedHourlyPrice24HoursAgo = 31.40m;

    /// <summary>Daily close of the pinned variant 7 days before the anchor day.</summary>
    public const decimal PinnedDailyClose7DaysAgo = 30.10m;

    /// <summary>Daily close of the pinned variant 30 days before the anchor day.</summary>
    public const decimal PinnedDailyClose30DaysAgo = 33.00m;

    public const decimal PinnedIndexCurrentValue = 1042.37m;

    public const decimal PinnedIndexPreviousClose = 1038.11m;

    /// <summary>Latest expected value of the Kilowatt Case (opening cost 3.39 follows from the pinned prices of the case and its key).</summary>
    public const decimal PinnedCaseExpectedValue = 2.88m;

    /// <summary>The asks of the pinned variants: price, quantity, highest buy order (Steam only), sales in 24 hours (Steam only).</summary>
    public static PinnedAsk? Find(string itemSlug, string variantSlug, short marketplaceIdentifier)
    {
        var key = (itemSlug, variantSlug, marketplaceIdentifier);
        return Asks.TryGetValue(key, out var ask) ? ask : null;
    }

    public static bool IsPinned(string itemSlug, string variantSlug) =>
        Asks.Keys.Any(key => key.ItemSlug == itemSlug && key.VariantSlug == variantSlug);

    private static readonly Dictionary<(string ItemSlug, string VariantSlug, short MarketplaceIdentifier), PinnedAsk> Asks = new()
    {
        // Reference price 31.65 (median of 31.20 and 32.10), lowest 30.85 on Waxpeer, quantity 165, listed value 5,741.45, spread 4.3760 percent.
        [(PinnedItemSlug, PinnedVariantSlug, 1)] = new(31.20m, 12, null, null),
        [(PinnedItemSlug, PinnedVariantSlug, 2)] = new(30.85m, 5, null, null),
        [(PinnedItemSlug, PinnedVariantSlug, 3)] = new(32.10m, 8, null, null),
        [(PinnedItemSlug, PinnedVariantSlug, 4)] = new(35.40m, 140, 29.50m, 20),

        // Reference price 0.90 (median of 0.89 and 0.91).
        [(CaseItemSlug, StandardVariantSlug, 1)] = new(0.89m, null, null, null),
        [(CaseItemSlug, StandardVariantSlug, 2)] = new(0.88m, null, null, null),
        [(CaseItemSlug, StandardVariantSlug, 3)] = new(0.91m, null, null, null),
        [(CaseItemSlug, StandardVariantSlug, 4)] = new(1.02m, null, null, null),

        // Reference price 2.49 (median of 2.48 and 2.50), so the opening cost of the case is 0.90 + 2.49 = 3.39.
        [(CaseKeyItemSlug, StandardVariantSlug, 1)] = new(2.48m, null, null, null),
        [(CaseKeyItemSlug, StandardVariantSlug, 2)] = new(2.47m, null, null, null),
        [(CaseKeyItemSlug, StandardVariantSlug, 3)] = new(2.51m, null, null, null),
        [(CaseKeyItemSlug, StandardVariantSlug, 4)] = new(2.50m, null, null, null),
    };
}
