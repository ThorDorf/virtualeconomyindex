namespace VirtualEconomyIndex.Web.Components.Toggle;

/// <summary>The values the Toggle markup is written from; every value is resolved by <see cref="ToggleViewComponent"/>.</summary>
/// <param name="Name">The form field name of the native checkbox.</param>
/// <param name="Label">The visible label, which states the on meaning.</param>
/// <param name="Checked">Whether the switch is on.</param>
/// <param name="Disabled">Whether the switch is disabled.</param>
/// <param name="Identifier">The <c>id</c> of the native checkbox; the name when no identifier was given.</param>
/// <param name="EnhanceKey">The <c>data-enhance</c> value of the native checkbox, or <c>null</c> when none is written.</param>
public sealed record ToggleViewModel(
    string Name,
    string Label,
    bool Checked,
    bool Disabled,
    string Identifier,
    string? EnhanceKey);
