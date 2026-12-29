namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>One choice of <c>_ToolTiles.cshtml</c>: a name, a value and a column as high as its share of the highest.</summary>
/// <param name="Label">What the line is, such as "Steam" or "Factory New".</param>
/// <param name="Value">The value as printed.</param>
/// <param name="SharePercent">The height of the column, 0 to 100; null for none.</param>
/// <param name="Url">The query string that chooses this line; null when it is no choice.</param>
/// <param name="IsCurrent">Whether the line is the chosen one.</param>
/// <param name="Detail">A few words beside the name, such as "2% fee", or null.</param>
public sealed record ToolRow(string Label, string Value, decimal? SharePercent = null, string? Url = null, bool IsCurrent = false, string? Detail = null);
