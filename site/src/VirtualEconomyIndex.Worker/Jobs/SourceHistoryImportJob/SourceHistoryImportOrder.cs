namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>
/// The order in which daily series are imported (task ING-062 step 3, decision DATA-10): variants of pages in the open cohort, then of
/// the next cohort (highest <c>release_priority</c> first), then the default variants that enough marketplaces list, by the value
/// traded in the last 30 days, because their item pages lack nothing but history; then all others by listed market capitalisation. In
/// the first two groups an item's default variant comes before its other variants, because the indexation gate of the item and
/// container pages reads that variant only.
/// </summary>
internal static class SourceHistoryImportOrder
{
    public static IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> Create(IReadOnlyList<ImportVariant> variants, IReadOnlyList<CohortPage> pages, int minimumMarketplaces)
    {
        ArgumentNullException.ThrowIfNull(variants);
        ArgumentNullException.ThrowIfNull(pages);

        // A variant can belong to several pages (its own and its item's); the best place wins.
        var places = pages.ToLookup(page => (page.PageType, page.EntityIdentifier));
        return
        [
            .. variants
                .Select(variant => (Position: Place(variant, places, minimumMarketplaces), Variant: variant))
                .OrderBy(entry => entry.Position),
        ];
    }

    /// <summary>The order for a game besides the main one: the items with the most money listed, then the most sold ones.</summary>
    public static IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> CreateForOtherGame(IReadOnlyList<ImportVariant> variants) =>
    [
        .. variants
            .Select(variant => (Position: variant.IsMostListed
                ? new VariantPosition(0, false, -variant.ListedValue, variant.VariantIdentifier)
                : new VariantPosition(1, false, -variant.SaleCount, variant.VariantIdentifier), Variant: variant))
            .OrderBy(entry => entry.Position),
    ];

    private static VariantPosition Place(ImportVariant variant, ILookup<(string PageType, int EntityIdentifier), CohortPage> places, int minimumMarketplaces)
    {
        var positions = places[("Item", variant.ItemIdentifier)]
            .Select(page => ToPosition(page, variant.VariantIdentifier, !variant.IsDefaultVariant))
            .Concat(places[("Variant", variant.VariantIdentifier)]
                .Select(page => ToPosition(page, variant.VariantIdentifier, isSecondary: false)));
        if (variant.ContainerIdentifier is { } container)
        {
            positions = positions.Concat(places[("Container", container)]
                .Select(page => ToPosition(page, variant.VariantIdentifier, !variant.IsDefaultVariant)));
        }

        return positions.Min()
            ?? (variant.IsDefaultVariant && variant.PricedMarketplaceCount >= minimumMarketplaces
                ? new VariantPosition(2, false, -variant.TradedValue, variant.VariantIdentifier)
                : new VariantPosition(3, false, -variant.ListedValue, variant.VariantIdentifier));
    }

    private static VariantPosition ToPosition(CohortPage page, int variantIdentifier, bool isSecondary) => page.IsInOpenCohort
        ? new VariantPosition(0, isSecondary, -page.ReleasePriority, variantIdentifier)
        : new VariantPosition(1, isSecondary, -page.ReleasePriority, variantIdentifier);
}
