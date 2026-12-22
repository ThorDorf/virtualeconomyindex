using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>Builds the <see cref="CasePageContext"/> from <see cref="IContainerPageQuery"/> and <see cref="IMarketplaceComparisonQuery"/>.</summary>
public sealed class CasePageContextFactory(IContainerPageQuery containerPageQuery, IMarketplaceComparisonQuery comparisonQuery)
{
    /// <summary>The context of the case page, or null when the game does not exist or the item is not a container.</summary>
    public async Task<CasePageContext?> CreateAsync(string gameSlug, string containerSlug, ChartRange range, CancellationToken cancellationToken)
    {
        var container = await containerPageQuery.GetAsync(gameSlug, containerSlug, cancellationToken).ConfigureAwait(false);
        if (container is null)
        {
            return null;
        }

        var variant = container.DefaultVariant;
        var comparison = variant is null
            ? null
            : await comparisonQuery.GetAsync(variant.Identifier, cancellationToken).ConfigureAwait(false);

        return new CasePageContext(container, comparison, range, variant?.Slug, variant?.ChangePercent24Hours, variant?.ChangePercent30Days);
    }
}
