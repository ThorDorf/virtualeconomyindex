namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Lines with bars, printed by <c>_ToolRows.cshtml</c>.</summary>
/// <param name="Label">What the lines are; it stands above them.</param>
/// <param name="Rows">The lines in the order they are shown.</param>
public sealed record ToolRows(string Label, IReadOnlyList<ToolRow> Rows);
