using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.Toggle;

/// <summary>
/// A switch built on a native checkbox with role <c>switch</c> (design document section 4.7). The component holds no
/// text of its own: the label is passed in, so it has no resource file.
/// </summary>
public sealed class ToggleViewComponent : ViewComponent
{
    /// <summary>Builds the switch.</summary>
    /// <param name="name">The form field name. Required.</param>
    /// <param name="label">The visible label, which states the on meaning. Required.</param>
    /// <param name="isChecked">Whether the switch is on.</param>
    /// <param name="disabled">Whether the switch is disabled.</param>
    /// <param name="identifier">The <c>id</c> of the checkbox; defaults to <paramref name="name"/>.</param>
    /// <param name="enhanceKey">The <c>data-enhance</c> value of the checkbox, for a script that enhances it.</param>
    public IViewComponentResult Invoke(
        string name,
        string label,
        bool isChecked = false,
        bool disabled = false,
        string? identifier = null,
        string? enhanceKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        var model = new ToggleViewModel(
            name,
            label,
            isChecked,
            disabled,
            string.IsNullOrWhiteSpace(identifier) ? name : identifier,
            string.IsNullOrWhiteSpace(enhanceKey) ? null : enhanceKey);

        return View("/Components/Toggle/Default.cshtml", model);
    }
}
