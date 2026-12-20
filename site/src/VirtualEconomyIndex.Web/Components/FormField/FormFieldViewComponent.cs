using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>
/// The labelled input with help text and a server-side error (design document section 4.7). The name and identifier come
/// from the model expression; the value and the first error come from <c>ModelState</c>. Validation rules belong to the
/// page models, not to this component.
/// </summary>
public sealed class FormFieldViewComponent : ViewComponent
{
    private const string EmailAutocomplete = "email";

    private readonly IStringLocalizer<FormFieldViewComponent> localizer;

    public FormFieldViewComponent(IStringLocalizer<FormFieldViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Renders the field.</summary>
    /// <param name="for">The model property the field edits. Required.</param>
    /// <param name="label">The visible label. Required.</param>
    /// <param name="help">The help text below the input.</param>
    /// <param name="type">The kind of value.</param>
    /// <param name="suffix">A unit such as "%" shown inside the control.</param>
    /// <param name="autocomplete">The <c>autocomplete</c> token; an email field defaults to <c>email</c>.</param>
    /// <param name="required">Whether the field is required; an optional field says "(optional)" in its label.</param>
    public IViewComponentResult Invoke(
        ModelExpression @for,
        string label,
        string? help = null,
        FormFieldType type = FormFieldType.Text,
        string? suffix = null,
        string? autocomplete = null,
        bool required = false)
    {
        ArgumentNullException.ThrowIfNull(@for);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        var fieldName = ViewData.TemplateInfo.GetFullHtmlFieldName(@for.Name);
        var identifier = FormFieldIdentifier.FromName(fieldName);

        ViewData.ModelState.TryGetValue(fieldName, out var entry);
        var errorMessage = entry?.Errors.FirstOrDefault()?.ErrorMessage;
        string? error = entry is { Errors.Count: > 0 }
            ? (string.IsNullOrWhiteSpace(errorMessage) ? localizer["InvalidValue"].Value : errorMessage)
            : null;

        var value = entry?.AttemptedValue ?? FormatValue(@for.Model);
        var effectiveAutocomplete = !string.IsNullOrWhiteSpace(autocomplete)
            ? autocomplete
            : type == FormFieldType.Email ? EmailAutocomplete : null;

        var model = new FormFieldViewModel(
            Identifier: identifier,
            Name: fieldName,
            Label: label,
            OptionalMarker: required ? null : localizer["OptionalMarker"].Value,
            Help: string.IsNullOrWhiteSpace(help) ? null : help,
            Error: error,
            Value: value,
            InputType: type switch
            {
                FormFieldType.Email => "email",
                FormFieldType.Url => "url",
                _ => "text",
            },
            IsNumber: type == FormFieldType.Number,
            Autocomplete: effectiveAutocomplete,
            Required: required,
            Suffix: string.IsNullOrWhiteSpace(suffix) ? null : suffix,
            RequiredMessage: required ? localizer["RequiredMessage"].Value : null,
            FormatMessage: type switch
            {
                FormFieldType.Email => localizer["EmailFormatMessage"].Value,
                FormFieldType.Number => localizer["NumberFormatMessage"].Value,
                FormFieldType.Url => localizer["UrlFormatMessage"].Value,
                _ => null,
            });

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/FormField/Default.cshtml", model);
    }

    private static string? FormatValue(object? modelValue) => modelValue switch
    {
        null => null,
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => modelValue.ToString(),
    };
}
