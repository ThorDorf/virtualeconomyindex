namespace VirtualEconomyIndex.Web.Components.Checkbox;

/// <summary>The values the Checkbox markup is written from; every value is resolved by <see cref="CheckboxViewComponent"/>.</summary>
/// <param name="Name">The form field name of the native checkbox.</param>
/// <param name="Label">The visible label, written to the right of the box.</param>
/// <param name="Value">The value submitted when the checkbox is checked.</param>
/// <param name="Checked">Whether the checkbox is checked.</param>
/// <param name="Disabled">Whether the checkbox is disabled.</param>
/// <param name="Identifier">The <c>id</c> of the native checkbox; the name when no identifier was given.</param>
/// <param name="Error">The error text, or <c>null</c> when there is no error.</param>
public sealed record CheckboxViewModel(
    string Name,
    string Label,
    string Value,
    bool Checked,
    bool Disabled,
    string Identifier,
    string? Error)
{
    /// <summary>The <c>id</c> of the error paragraph, derived from the identifier.</summary>
    public string ErrorIdentifier => Identifier + "-error";

    /// <summary>The <c>aria-describedby</c> value: the error paragraph when there is an error, otherwise nothing.</summary>
    public string? DescribedBy => Error is null ? null : ErrorIdentifier;
}
