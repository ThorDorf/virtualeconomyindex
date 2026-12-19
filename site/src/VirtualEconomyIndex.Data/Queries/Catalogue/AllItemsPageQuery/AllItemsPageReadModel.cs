namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One page of the all-items sitemap. <see cref="PageCount"/> is at least 1, so an empty game has one empty page;
/// <see cref="TotalCount"/> counts the items of all pages.
/// </summary>
public sealed record AllItemsPageReadModel(
    AllItemsPageGameReadModel Game,
    int PageNumber,
    int PageCount,
    int TotalCount,
    IReadOnlyList<AllItemsPageItemReadModel> Items);
