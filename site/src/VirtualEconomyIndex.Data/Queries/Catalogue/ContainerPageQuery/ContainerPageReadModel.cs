using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The case page. <see cref="IndexState"/> is the state of the <c>Container</c> page, <c>Hidden</c> when it has no
/// <c>page_index_states</c> row. <see cref="ReferencePrice"/> is that of the container item's default variant.
/// <see cref="Key"/> is <c>null</c> when the container needs no key; <see cref="Valuation"/> is <c>null</c> when the
/// container has no valuation yet. <see cref="ValuationHistory"/> holds the last 90 days, oldest first.
/// </summary>
public sealed record ContainerPageReadModel(
    ContainerPageGameReadModel Game,
    ContainerPageContainerReadModel Container,
    IndexState IndexState,
    PriceReadModel? ReferencePrice,
    ContainerPageKeyReadModel? Key,
    IReadOnlyList<ContainerPageTierReadModel> Tiers,
    ContainerPageValuationReadModel? Valuation,
    IReadOnlyList<ContainerPageValuationPointReadModel> ValuationHistory,
    IReadOnlyList<ContainerPageCollectionReadModel> Collections)
{
    /// <summary>The variant of the container's item; <c>null</c> when it has none.</summary>
    public ContainerPageDefaultVariantReadModel? DefaultVariant { get; init; }
}
