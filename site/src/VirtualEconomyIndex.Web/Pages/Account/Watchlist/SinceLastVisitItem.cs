namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>One item of <see cref="SinceLastVisitView"/>.</summary>
/// <param name="Name">The item name.</param>
/// <param name="Path">Its page.</param>
/// <param name="ImageKey">The picture key, or null.</param>
/// <param name="Tint">The hue step of the ground.</param>
/// <param name="ValueText">The change, or the price of an item that did not change.</param>
public sealed record SinceLastVisitItem(string Name, string Path, string? ImageKey, int? Tint, string ValueText);
