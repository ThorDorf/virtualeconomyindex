namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A page of an item list. <see cref="Category"/> is <c>null</c> for the whole game; <see cref="TotalCount"/> counts all pages.</summary>
public sealed record ItemListReadModel(
    ItemListGameReadModel Game,
    ItemListCategoryReadModel? Category,
    IReadOnlyList<BreadcrumbEntryReadModel> Breadcrumb,
    IReadOnlyList<ItemListItemReadModel> Items,
    int TotalCount);
