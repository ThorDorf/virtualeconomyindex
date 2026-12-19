namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>One rule block of a token file: its selector (or at-rule prelude) and its custom properties by name, for example <c>--color-canvas</c>.</summary>
public sealed record TokenCssBlock(string Selector, IReadOnlyDictionary<string, string> Declarations);
