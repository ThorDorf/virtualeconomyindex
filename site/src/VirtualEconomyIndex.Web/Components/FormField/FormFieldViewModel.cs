namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>The values the FormField markup is written from; every value is resolved by <see cref="FormFieldViewComponent"/>.</summary>
/// <param name="Identifier">The <c>id</c> of the input.</param>
/// <param name="Name">The full field name, written as the <c>name</c> attribute.</param>
/// <param name="Label">The visible label text, without the optional marker.</param>
/// <param name="OptionalMarker">The text "(optional)", or <c>null</c> when the field is required.</param>
/// <param name="Help">The help text, or <c>null</c>.</param>
/// <param name="Error">The first error of the field, or <c>null</c>.</param>
/// <param name="Value">The value to show: the attempted value of a failed post, else the model value.</param>
/// <param name="InputType">The <c>type</c> attribute.</param>
/// <param name="IsNumber">Whether the input is a decimal number (<c>inputmode="decimal"</c>, class <c>numeric</c>).</param>
/// <param name="Autocomplete">The <c>autocomplete</c> attribute, or <c>null</c>.</param>
/// <param name="Required">Whether the input carries <c>required</c>.</param>
/// <param name="Suffix">The unit shown inside the control, or <c>null</c>.</param>
/// <param name="RequiredMessage">The text <c>form-validation.js</c> shows for a missing value, or <c>null</c> when the field is optional.</param>
/// <param name="FormatMessage">The text <c>form-validation.js</c> shows for a malformed value, or <c>null</c> when the type has no format.</param>
public sealed record FormFieldViewModel(
    string Identifier,
    string Name,
    string Label,
    string? OptionalMarker,
    string? Help,
    string? Error,
    string? Value,
    string InputType,
    bool IsNumber,
    string? Autocomplete,
    bool Required,
    string? Suffix,
    string? RequiredMessage,
    string? FormatMessage)
{
    /// <summary>The <c>id</c> of the help paragraph.</summary>
    public string HelpIdentifier => Identifier + "-help";

    /// <summary>The <c>id</c> of the error paragraph.</summary>
    public string ErrorIdentifier => Identifier + "-error";

    /// <summary>The value of <c>aria-describedby</c>: only the elements that are present, or <c>null</c> when there are none.</summary>
    public string? DescribedBy
    {
        get
        {
            var identifiers = new List<string>(2);
            if (Help is not null)
            {
                identifiers.Add(HelpIdentifier);
            }

            if (Error is not null)
            {
                identifiers.Add(ErrorIdentifier);
            }

            return identifiers.Count == 0 ? null : string.Join(' ', identifiers);
        }
    }
}
