namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The items a tool answers with, as a row of pictures printed by <c>_ToolResults.cshtml</c>.</summary>
/// <param name="Label">What the items are, such as "You get one of these".</param>
/// <param name="Items">The items, each linking to its page.</param>
/// <param name="IsWindow">Whether they fill a window that scrolls down on a wide screen, for a tool with many results.</param>
public sealed record ToolResults(string Label, IReadOnlyList<ToolStripItem> Items, bool IsWindow = false);
