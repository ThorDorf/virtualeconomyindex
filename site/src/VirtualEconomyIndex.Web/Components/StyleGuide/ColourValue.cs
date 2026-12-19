namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>A colour token's value in one theme and its contrast ratio against the four background layers of that theme (canvas, surface, raised, overlay); an entry is <c>null</c> when the value is not <c>#rrggbb</c>.</summary>
public sealed record ColourValue(string Value, IReadOnlyList<double?> Contrast);
