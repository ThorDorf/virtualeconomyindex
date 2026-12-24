namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>A page as the owner knows it.</summary>
/// <param name="Name">The name of the item, the game or the page.</param>
/// <param name="Note">The game or the part of the site the page belongs to, or null.</param>
/// <param name="ImageKey">The picture of the item, or of the game for its other pages, or null.</param>
public sealed record VisitedPageName(string Name, string? Note, string? ImageKey);
