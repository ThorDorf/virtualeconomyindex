using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>The values the pagination markup is written from; every value is resolved by <see cref="PaginationViewComponent"/>.</summary>
/// <param name="NavigationLabel">The accessible name of the navigation landmark.</param>
/// <param name="PreviousLabel">The visible text of the Previous link.</param>
/// <param name="NextLabel">The visible text of the Next link.</param>
/// <param name="EllipsisLabel">The character that stands for skipped page numbers.</param>
/// <param name="Status">"Page 3 of 40", with the numbers marked up as numeric.</param>
/// <param name="Entries">The entries in order, with their page numbers already formatted.</param>
public sealed record PaginationViewModel(
    string NavigationLabel,
    string PreviousLabel,
    string NextLabel,
    string EllipsisLabel,
    HtmlString Status,
    IReadOnlyList<PaginationViewEntry> Entries);
