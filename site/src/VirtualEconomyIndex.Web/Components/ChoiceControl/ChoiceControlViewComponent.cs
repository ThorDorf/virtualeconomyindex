using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.ChoiceControl;

/// <summary>
/// The one control for a small choice, such as a time range or a view, placed directly beside what it changes. Every choice
/// is a plain link, so it works without JavaScript.
/// </summary>
public sealed class ChoiceControlViewComponent : ViewComponent
{
    /// <param name="label">What is being chosen, for screen readers, such as "Time range".</param>
    /// <param name="items">Two to nine choices. At most one is current.</param>
    public IViewComponentResult Invoke(string label, IReadOnlyList<ChoiceItem> items)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count(item => item.IsCurrent) > 1)
        {
            throw new ArgumentException("At most one choice is current.", nameof(items));
        }

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ChoiceControl/Default.cshtml", new ChoiceControlViewModel(label, items));
    }
}
