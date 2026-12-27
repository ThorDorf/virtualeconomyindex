using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>Builds the <see cref="ItemPageContext"/> of an item page from <see cref="IItemPageQuery"/> and <see cref="IMarketplaceComparisonQuery"/>.</summary>
public sealed class ItemPageContextFactory(IItemPageQuery itemPageQuery, IMarketplaceComparisonQuery comparisonQuery, IPageIndexStateResolver indexStates)
{
    /// <summary>The parameter that shows another variant than the default one, for variants without a served page of their own (decision URL-4).</summary>
    public const string VariantParameter = "variant";

    /// <summary>The parameter that draws another item or an index beside this one (task WEB-075).</summary>
    public const string CompareParameter = "compare";

    /// <summary>The <c>range</c> values every page with a graph accepts (decision URL-4); the bare URL is 90 days.</summary>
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

    /// <summary>As <see cref="TryParseRange"/>, with the year and the 24 hours that the graph of an item or a case also shows (decision MON-1).</summary>
    public static bool TryParseItemRange(string? value, out ChartRange range)
    {
        if (string.Equals(value, ChartRangeLinks.Value(ChartRange.OneYear), StringComparison.Ordinal))
        {
            range = ChartRange.OneYear;
            return true;
        }

        if (string.Equals(value, ChartRangeLinks.Value(ChartRange.OneDay), StringComparison.Ordinal))
        {
            range = ChartRange.OneDay;
            return true;
        }

        return TryParseRange(value, out range);
    }

    /// <summary>The context of the item page for the given variant, or the default one; null when the game, the item or that variant does not exist.</summary>
    public async Task<ItemPageContext?> CreateAsync(string gameSlug, string itemSlug, ChartRange range, CancellationToken cancellationToken, string? variantSlug = null)
    {
        var item = await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken).ConfigureAwait(false);
        if (item is null)
        {
            return null;
        }

        var variant = variantSlug is null
            ? item.Variants.FirstOrDefault(candidate => candidate.Identifier == item.DefaultVariantIdentifier) ?? (item.Variants.Count > 0 ? item.Variants[0] : null)
            : item.Variants.FirstOrDefault(candidate => string.Equals(candidate.Slug, variantSlug, StringComparison.Ordinal));
        if (variantSlug is not null && variant is null)
        {
            return null;
        }

        var comparison = variant is null
            ? null
            : await comparisonQuery.GetAsync(variant.Identifier, cancellationToken).ConfigureAwait(false);

        item = item with { Breadcrumb = await WithoutHiddenListsAsync(item.Breadcrumb, cancellationToken).ConfigureAwait(false) };
        return new ItemPageContext(item, variant, IsVariantPage: false, comparison, range);
    }

    /// <summary>The breadcrumb whose list pages (everything between the game and the item) have no path when they are not served.</summary>
    private async Task<IReadOnlyList<BreadcrumbEntryReadModel>> WithoutHiddenListsAsync(IReadOnlyList<BreadcrumbEntryReadModel> breadcrumb, CancellationToken cancellationToken)
    {
        var entries = breadcrumb.ToList();
        for (var position = 1; position < entries.Count - 1; position++)
        {
            if (entries[position].Path is { } path && await indexStates.ResolveAsync(path, cancellationToken).ConfigureAwait(false) == IndexState.Hidden)
            {
                entries[position] = entries[position] with { Path = null };
            }
        }

        return entries;
    }
}
