namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>The first cell of an item row: its image beside the link to its page; plain text without one.</summary>
public sealed record ItemNameCellModel(string Name, string? Path, string? ImageSourceUrl);
