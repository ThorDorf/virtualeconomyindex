using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The item page. <see cref="IndexState"/> is <c>Hidden</c> when the item has no <c>page_index_states</c> row.
/// <see cref="Breadcrumb"/> starts at the game and ends at the item; the page adds its own home entry.
/// </summary>
public sealed record ItemPageReadModel(
    ItemPageGameReadModel Game,
    ItemPageItemReadModel Item,
    IndexState IndexState,
    IReadOnlyList<BreadcrumbEntryReadModel> Breadcrumb,
    int? DefaultVariantIdentifier,
    IReadOnlyList<ItemPageVariantReadModel> Variants,
    IReadOnlyList<ItemPageCollectionReadModel> Collections,
    IReadOnlyList<ItemPageContainerReadModel> Containers,
    IReadOnlyList<ItemPageIndexMembershipReadModel> IndexMemberships,
    IReadOnlyList<ItemPageRelatedItemReadModel> RelatedItems);
