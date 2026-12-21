using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;

#pragma warning disable CA1716 // The namespace name is fixed by the component convention (C1): Components.{Name}.
namespace VirtualEconomyIndex.Web.Components.Select;

/// <summary>
/// A native select inside the FormField frame: label, help text and a server-side error (design document section 4.7).
/// The name and identifier come from the model expression; the selected option comes from the model value (or the attempted
/// value of a failed post), and the first error comes from <c>ModelState</c>. The component has no script.
/// </summary>
public sealed class SelectViewComponent : ViewComponent
{
    private readonly IStringLocalizer<SelectViewComponent> localizer;

    public SelectViewComponent(IStringLocalizer<SelectViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Renders the select.</summary>
    /// <param name="for">The model property the select edits. Required.</param>
    /// <param name="label">The visible label. Required.</param>
    /// <param name="options">The options, in display order. Required.</param>
    /// <param name="help">The help text below the select.</param>
    /// <param name="required">Whether the select is required; an optional select says "(optional)" in its label.</param>
    public IViewComponentResult Invoke(
        ModelExpression @for,
        string label,
        IReadOnlyList<SelectListItem> options,
        string? help = null,
        bool required = false)
    {
        ArgumentNullException.ThrowIfNull(@for);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(options);

        var fieldName = ViewData.TemplateInfo.GetFullHtmlFieldName(@for.Name);
        var identifier = TagBuilder.CreateSanitizedId(fieldName, "_");

        ViewData.ModelState.TryGetValue(fieldName, out var entry);
        var errorMessage = entry?.Errors.FirstOrDefault()?.ErrorMessage;
        string? error = entry is { Errors.Count: > 0 }
            ? (string.IsNullOrWhiteSpace(errorMessage) ? localizer["InvalidValue"].Value : errorMessage)
            : null;

        var currentValue = entry?.AttemptedValue ?? FormatValue(@for.Model);

        var model = new SelectViewModel(
            Identifier: identifier,
            Name: fieldName,
            Label: label,
            OptionalMarker: required ? null : localizer["OptionalMarker"].Value,
            Help: string.IsNullOrWhiteSpace(help) ? null : help,
            Error: error,
            Options: options
                .Select(item => new SelectOptionViewModel(
                    item.Value ?? item.Text,
                    item.Text,
                    currentValue is null ? item.Selected : string.Equals(item.Value, currentValue, StringComparison.Ordinal)))
                .ToList(),
            Required: required);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Select/Default.cshtml", model);
    }

    private static string? FormatValue(object? modelValue) => modelValue switch
    {
        null => null,
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => modelValue.ToString(),
    };
}
#pragma warning restore CA1716
