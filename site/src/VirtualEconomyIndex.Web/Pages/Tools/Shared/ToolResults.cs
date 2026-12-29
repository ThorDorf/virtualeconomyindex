namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The items a tool answers with, as pictures printed by <c>_ToolResults.cshtml</c>.</summary>
/// <param name="Items">The items, each linking to its page.</param>
public sealed record ToolResults(IReadOnlyList<ToolStripItem> Items);
