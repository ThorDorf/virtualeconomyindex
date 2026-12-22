using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.ItemGrid;

/// <summary>A heading and a grid of item cards (design document section 4.4). An empty list renders nothing.</summary>
public sealed class ItemGridViewComponent : ViewComponent
{
    private const int FourColumns = 4;
    private const int SixColumns = 6;

    /// <summary>Builds the grid.</summary>
    /// <param name="items">The items, in the order they are shown.</param>
    /// <param name="heading">The heading text.</param>
    /// <param name="headingLevel">2 or 3.</param>
    /// <param name="maximumColumns">6, or 4 on a page with a rail.</param>
    public IViewComponentResult Invoke(IReadOnlyList<ItemGridEntry> items, string heading, int headingLevel = 2, int maximumColumns = SixColumns)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(heading);
        if (headingLevel is not (2 or 3))
        {
            throw new ArgumentOutOfRangeException(nameof(headingLevel), headingLevel, "The heading level is 2 or 3.");
        }

        if (maximumColumns is not (FourColumns or SixColumns))
        {
            throw new ArgumentOutOfRangeException(nameof(maximumColumns), maximumColumns, "The maximum is 4 or 6 columns.");
        }

        return items.Count == 0
            ? Content(string.Empty)
            : View("/Components/ItemGrid/Default.cshtml", new ItemGridViewModel(items, heading, "item-grid-" + Slug(heading), headingLevel, maximumColumns == FourColumns));
    }

    private static string Slug(string text) => string.Join(
        '-',
        new string([.. text.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
