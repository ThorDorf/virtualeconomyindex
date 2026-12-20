namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>
/// The position of a visitor in a paged list (design document section 4.3). Page 1 links to <see cref="BaseUrl"/>
/// itself; every other page adds or replaces the query parameter <c>page</c> (decision URL-4). The values are checked
/// by <see cref="PaginationBuilder.Build"/>.
/// </summary>
/// <param name="CurrentPage">The page being shown, from 1.</param>
/// <param name="TotalPages">The number of pages; 0 or 1 renders nothing.</param>
/// <param name="BaseUrl">The URL of page 1, possibly with a query string that is kept on every page.</param>
/// <param name="PageSize">The number of rows on one page.</param>
public sealed record PaginationModel(int CurrentPage, int TotalPages, string BaseUrl, int PageSize = 50);
