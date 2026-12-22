using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>
/// Builds the <see cref="CasePageContext"/> from <see cref="IContainerPageQuery"/> and <see cref="IMarketplaceComparisonQuery"/>.
/// The container read model does not carry the identifier of the container's variant, so <see cref="IItemPageQuery"/> (a
/// container is an item with exactly one variant) supplies it; see the completion note.
/// </summary>
public sealed class CasePageContextFactory(
    IContainerPageQuery containerPageQuery,
    IItemPageQuery itemPageQuery,
    IMarketplaceComparisonQuery comparisonQuery)
{
    /// <summary>The context of the case page, or null when the game does not exist or the item is not a container.</summary>
    public async Task<CasePageContext?> CreateAsync(string gameSlug, string containerSlug, ChartRange range, CancellationToken cancellationToken)
    {
        var container = await containerPageQuery.GetAsync(gameSlug, containerSlug, cancellationToken).ConfigureAwait(false);
        if (container is null)
        {
            return null;
        }

        var item = await itemPageQuery.GetAsync(gameSlug, containerSlug, cancellationToken).ConfigureAwait(false);
        var variant = item?.Variants.FirstOrDefault(candidate => candidate.Identifier == item.DefaultVariantIdentifier)
            ?? (item is { Variants.Count: > 0 } ? item.Variants[0] : null);
        var comparison = variant is null
            ? null
            : await comparisonQuery.GetAsync(variant.Identifier, cancellationToken).ConfigureAwait(false);

        return new CasePageContext(container, comparison, range, variant?.Slug, variant?.ChangePercent24Hours, variant?.ChangePercent30Days);
    }
}
