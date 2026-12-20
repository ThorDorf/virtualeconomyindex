using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>
/// Turns the variants of one game into one <see cref="MarketCapitalisationSnapshot"/> per scope: the game, each item class and
/// each category (a category includes its children). The sums are calls of <see cref="MarketCapitalisationCalculator"/> (rule 10).
/// </summary>
public static class CapitalisationSnapshotBuilder
{
    /// <summary>The longest category chain walked upwards; the data model allows a depth of 2, the limit only stops a loop.</summary>
    private const int MaximumCategoryDepth = 16;

    /// <param name="catalogue">The scopes and variants of the game.</param>
    /// <param name="prices">The price of each variant that has one, with its marketplace count.</param>
    /// <param name="listingTotals">The daily listing totals of the supply window, by variant.</param>
    /// <param name="snapshotAtUtc">The <c>snapshot_at_utc</c> of every row.</param>
    /// <param name="isDailyClose">The <c>is_daily_close</c> of every row.</param>
    /// <param name="minimumMarketplaces"><c>MarketCapitalisation:MinimumMarketplaces</c>.</param>
    /// <returns>The <c>Game</c> row, then the item classes and the categories in ascending order of identifier.</returns>
    public static IReadOnlyList<MarketCapitalisationSnapshot> Build(
        CapitalisationCatalogue catalogue,
        IReadOnlyDictionary<int, CapitalisationPrice> prices,
        IReadOnlyDictionary<int, IReadOnlyList<int>> listingTotals,
        DateTime snapshotAtUtc,
        bool isDailyClose,
        int minimumMarketplaces)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(listingTotals);

        var gameVariants = new List<VariantCapitalisationInput>(catalogue.Variants.Count);
        var classVariants = catalogue.ItemClassIdentifiers.Distinct().ToDictionary(identifier => (int)identifier, _ => new List<VariantCapitalisationInput>());
        var categoryVariants = catalogue.Categories.ToDictionary(category => category.CategoryIdentifier, _ => new List<VariantCapitalisationInput>());
        var parents = catalogue.Categories.ToDictionary(category => category.CategoryIdentifier, category => category.ParentCategoryIdentifier);

        foreach (var variant in catalogue.Variants)
        {
            prices.TryGetValue(variant.VariantIdentifier, out var price);
            listingTotals.TryGetValue(variant.VariantIdentifier, out var totals);
            var input = new VariantCapitalisationInput(
                variant.VariantIdentifier,
                price?.Price,
                price?.MarketplaceCount ?? 0,
                totals ?? [],
                variant.EstimatedSupply);

            gameVariants.Add(input);
            AddTo(classVariants, variant.ItemClassIdentifier, input);

            var category = variant.CategoryIdentifier;
            for (var depth = 0; category is { } current && depth < MaximumCategoryDepth; depth++)
            {
                AddTo(categoryVariants, current, input);
                category = parents.GetValueOrDefault(current);
            }
        }

        var rows = new List<MarketCapitalisationSnapshot>(1 + classVariants.Count + categoryVariants.Count)
        {
            CreateRow(CapitalisationScopeType.Game, catalogue.GameIdentifier, gameVariants, snapshotAtUtc, isDailyClose, minimumMarketplaces),
        };
        rows.AddRange(classVariants.OrderBy(pair => pair.Key).Select(pair =>
            CreateRow(CapitalisationScopeType.ItemClass, pair.Key, pair.Value, snapshotAtUtc, isDailyClose, minimumMarketplaces)));
        rows.AddRange(categoryVariants.OrderBy(pair => pair.Key).Select(pair =>
            CreateRow(CapitalisationScopeType.Category, pair.Key, pair.Value, snapshotAtUtc, isDailyClose, minimumMarketplaces)));
        return rows;
    }

    private static void AddTo(Dictionary<int, List<VariantCapitalisationInput>> scopes, int scopeIdentifier, VariantCapitalisationInput input)
    {
        if (!scopes.TryGetValue(scopeIdentifier, out var list))
        {
            list = [];
            scopes[scopeIdentifier] = list;
        }

        list.Add(input);
    }

    private static MarketCapitalisationSnapshot CreateRow(
        CapitalisationScopeType scopeType,
        int scopeIdentifier,
        List<VariantCapitalisationInput> variants,
        DateTime snapshotAtUtc,
        bool isDailyClose,
        int minimumMarketplaces)
    {
        var total = MarketCapitalisationCalculator.Total(variants, minimumMarketplaces);
        return new MarketCapitalisationSnapshot
        {
            ScopeType = scopeType,
            ScopeIdentifier = scopeIdentifier,
            SnapshotAtUtc = snapshotAtUtc,
            IsDailyClose = isDailyClose,
            ListedValue = total.ListedValue,
            EstimatedCapitalisation = EstimatedCapitalisation(variants, minimumMarketplaces),
            VariantCount = total.VariantCount,
            PricedVariantCount = total.PricedVariantCount,
        };
    }

    /// <summary>
    /// The sum of price × estimated supply over the counted variants that have an estimated supply, <c>null</c> when none has
    /// (task ING-033 step 3). The calculator returns <c>null</c> as soon as one counted variant lacks a supply, so it is given
    /// only the variants that have one. No supply is invented.
    /// </summary>
    private static decimal? EstimatedCapitalisation(List<VariantCapitalisationInput> variants, int minimumMarketplaces)
    {
        var withSupply = variants.Where(variant => variant.EstimatedSupply is not null).ToList();
        if (withSupply.Count == 0)
        {
            return null;
        }

        var total = MarketCapitalisationCalculator.Total(withSupply, minimumMarketplaces);
        return total.PricedVariantCount == 0 ? null : total.EstimatedCapitalisation;
    }
}
