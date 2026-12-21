using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>Builds the trade-up paths of a collection from the prices of its read model. No probability arithmetic.</summary>
public static class TradeUpPathBuilder
{
    /// <summary>
    /// The paths from the lowest tier upwards. <paramref name="tiers"/> is ordered highest first, as the read model returns
    /// it. Unpriced items are skipped; a tier with no priced input, or whose tier above has no priced item, has no path.
    /// </summary>
    public static IReadOnlyList<TradeUpPath> Build(IReadOnlyList<CollectionPageTierReadModel> tiers)
    {
        ArgumentNullException.ThrowIfNull(tiers);

        var paths = new List<TradeUpPath>();
        for (var index = tiers.Count - 1; index > 0; index--)
        {
            var tier = tiers[index];
            var above = tiers[index - 1];
            var input = tier.Items
                .Where(item => item.ReferencePrice is not null)
                .OrderBy(item => item.ReferencePrice!.Amount)
                .ThenBy(item => item.Identifier)
                .FirstOrDefault();
            var outcomes = above.Items.Where(item => item.ReferencePrice is not null).ToList();
            if (input is not null && outcomes.Count > 0)
            {
                paths.Add(new TradeUpPath(tier.RarityName, above.RarityName, input, outcomes));
            }
        }

        return paths;
    }
}
