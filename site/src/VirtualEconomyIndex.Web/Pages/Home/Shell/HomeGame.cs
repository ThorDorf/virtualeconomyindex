namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>A game with the item that stands for it.</summary>
public sealed record HomeGame(string Name, string Path, string? ImageKey, string Tint, string? PriceText, string? ItemName);
