using VirtualEconomyIndex.Web.Features.Analytics;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>The visit estimate of one kind of page over the shown days.</summary>
/// <param name="Type">The kind of page.</param>
/// <param name="Entries">Visits that started on such a page.</param>
/// <param name="Pages">Such pages that were opened.</param>
/// <param name="LedOn">Pages that were opened from such a page.</param>
public sealed record VisitPageTypeRow(VisitPageType Type, long Entries, long Pages, long LedOn)
{
    /// <summary>How many other pages were opened from one such page on average, or null when none was opened. More than 1 is possible.</summary>
    public double? LedOnPerPage => Pages == 0 ? null : (double)LedOn / Pages;
}
