using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.Checkbox;

/// <summary>
/// A native checkbox whose whole row is the target (design document section 4.7). The component holds no text of its
/// own: the label and the error text are passed in, so it has no resource file.
/// </summary>
public sealed class CheckboxViewComponent : ViewComponent
{
    /// <summary>Builds the checkbox.</summary>
    /// <param name="name">The form field name. Required.</param>
    /// <param name="label">The visible label. Required.</param>
    /// <param name="value">The value submitted when checked; <c>"true"</c> by default.</param>
    /// <param name="isChecked">Whether the checkbox is checked.</param>
    /// <param name="disabled">Whether the checkbox is disabled.</param>
    /// <param name="identifier">The <c>id</c> of the checkbox; defaults to <paramref name="name"/>.</param>
    /// <param name="error">The error text shown below the row; <c>null</c> for no error.</param>
    public IViewComponentResult Invoke(
        string name,
        string label,
        string value = "true",
        bool isChecked = false,
        bool disabled = false,
        string? identifier = null,
        string? error = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var model = new CheckboxViewModel(
            name,
            label,
            value,
            isChecked,
            disabled,
            string.IsNullOrWhiteSpace(identifier) ? name : identifier,
            string.IsNullOrWhiteSpace(error) ? null : error);

        return View("/Components/Checkbox/Default.cshtml", model);
    }
}
