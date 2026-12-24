namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One category of a game, chosen by the picture of an item in it.</summary>
public sealed record GameHubCategoryCard(string Name, string Path, string? ImageKey);
