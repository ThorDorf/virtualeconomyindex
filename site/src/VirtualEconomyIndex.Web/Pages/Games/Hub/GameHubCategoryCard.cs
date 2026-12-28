namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One category of a game, chosen by the picture of an item in it.</summary>
/// <param name="Name">The name of the category.</param>
/// <param name="Path">Its list page.</param>
/// <param name="ImageKey">The picture of an item in it.</param>
/// <param name="ItemCount">How many items it holds; null where that is not counted.</param>
public sealed record GameHubCategoryCard(string Name, string Path, string? ImageKey, int? ItemCount = null);
