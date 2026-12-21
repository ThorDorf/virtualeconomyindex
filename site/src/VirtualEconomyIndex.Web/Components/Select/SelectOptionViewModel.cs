#pragma warning disable CA1716 // The namespace name is fixed by the component convention (C1): Components.{Name}.
namespace VirtualEconomyIndex.Web.Components.Select;

/// <summary>One <c>option</c> of the select.</summary>
/// <param name="Value">The <c>value</c> attribute, sent when the option is chosen.</param>
/// <param name="Text">The text the visitor reads.</param>
/// <param name="Selected">Whether the option is the chosen one.</param>
public sealed record SelectOptionViewModel(string Value, string Text, bool Selected);
#pragma warning restore CA1716
