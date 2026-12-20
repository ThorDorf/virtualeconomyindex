using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>Builds the <see cref="ItemPageContext"/> of an item page from <see cref="IItemPageQuery"/> and <see cref="IMarketplaceComparisonQuery"/>.</summary>
public sealed class ItemPageContextFactory(IItemPageQuery itemPageQuery, IMarketplaceComparisonQuery comparisonQuery)
{
    /// <summary>The <c>range</c> values the page accepts (decision URL-4); the bare URL is 90 days.</summary>
    public static IReadOnlyDictionary<string, ChartRange> RangeValues { get; } = new Dictionary<string, ChartRange>(StringComparer.Ordinal)
    {
        ["7-days"] = ChartRange.SevenDays,
        ["30-days"] = ChartRange.ThirtyDays,
        ["90-days"] = ChartRange.NinetyDays,
    };

    /// <summary>Parses the <c>range</c> parameter: absent is 90 days, a value outside <see cref="RangeValues"/> is false.</summary>
    public static bool TryParseRange(string? value, out ChartRange range)
    {
        if (value is null)
        {
            range = ChartRange.NinetyDays;
            return true;
        }

        return RangeValues.TryGetValue(value, out range);
    }

    /// <summary>The context of the item page for the default variant, or null when the game or the item does not exist.</summary>
    public async Task<ItemPageContext?> CreateAsync(string gameSlug, string itemSlug, ChartRange range, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken).ConfigureAwait(false);
        if (item is null)
        {
            return null;
        }

        var variant = item.Variants.FirstOrDefault(candidate => candidate.Identifier == item.DefaultVariantIdentifier)
            ?? (item.Variants.Count > 0 ? item.Variants[0] : null);
        var comparison = variant is null
            ? null
            : await comparisonQuery.GetAsync(variant.Identifier, cancellationToken).ConfigureAwait(false);

        return new ItemPageContext(item, variant, IsVariantPage: false, comparison, range);
    }
}
