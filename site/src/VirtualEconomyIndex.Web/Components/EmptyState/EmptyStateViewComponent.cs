using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.EmptyState;

/// <summary>
/// The centred message a component shows when it has nothing to list (design document section 4.10). Callers pass their
/// own text. The action button is drawn only when both the action text and the action URL are given; a missing icon
/// name is refused at once.
/// </summary>
public sealed class EmptyStateViewComponent : ViewComponent
{
    /// <summary>Renders the empty state.</summary>
    public IViewComponentResult Invoke(
        string title,
        string text,
        string? actionText = null,
        string? actionUrl = null,
        string icon = IconNames.Inbox)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(icon);

        if (!IconNames.All.Contains(icon))
        {
            throw new ArgumentOutOfRangeException(nameof(icon), icon, "The icon is not in the sprite.");
        }

        var hasAction = !string.IsNullOrWhiteSpace(actionText) && !string.IsNullOrWhiteSpace(actionUrl);
        var model = new EmptyStateViewModel(
            Title: title,
            Text: text,
            Icon: icon,
            ActionText: hasAction ? actionText : null,
            ActionUrl: hasAction ? actionUrl : null);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/EmptyState/Default.cshtml", model);
    }
}
