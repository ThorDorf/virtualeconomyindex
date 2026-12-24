namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One page of the all-items sitemap. <see cref="PageCount"/> is at least 1, so an empty game has one empty page;
/// <see cref="TotalCount"/> counts the items of all pages and <see cref="ContentModifiedAtUtc"/> is the newest content
/// change among them, null for an empty game.
/// <see cref="Groups"/> are the letters of all pages in the order of names, and empty in the order of prices.
/// </summary>
public sealed record AllItemsPageReadModel(
    AllItemsPageGameReadModel Game,
    int PageNumber,
    int PageCount,
    int TotalCount,
    DateTime? ContentModifiedAtUtc,
    IReadOnlyList<AllItemsPageItemReadModel> Items,
    IReadOnlyList<AllItemsPageGroupReadModel> Groups);
