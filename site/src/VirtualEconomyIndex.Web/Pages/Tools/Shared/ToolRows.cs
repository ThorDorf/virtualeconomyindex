namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Choices with a price each, printed side by side by <c>_ToolTiles.cshtml</c>.</summary>
/// <param name="Key">Names the row on the page.</param>
/// <param name="Label">What is chosen; it stands above them.</param>
/// <param name="Rows">The choices in the order they are shown.</param>
public sealed record ToolRows(string Key, string Label, IReadOnlyList<ToolRow> Rows);
