namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One other page of a game, in the row at the end of its start page.</summary>
/// <param name="Name">What the page shows, such as "Cheapest knives".</param>
/// <param name="Url">Its address.</param>
/// <param name="ImageKey">A picture from the page, or null.</param>
/// <param name="Figure">A number from the page, such as what a goal costs; or null.</param>
public sealed record GameHubMoreTile(string Name, string Url, string? ImageKey = null, string? Figure = null);
