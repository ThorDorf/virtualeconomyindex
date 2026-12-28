namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The best known item of a game.</summary>
/// <param name="Name">The name, without what stands in brackets.</param>
/// <param name="Path">The page of the item, or that of the game while the item has none.</param>
/// <param name="ImageKey">Its picture.</param>
/// <param name="PriceText">The current price.</param>
/// <param name="CardPriceText">The price as the picture of a link prints it.</param>
public sealed record HomeStar(string Name, string Path, string ImageKey, string PriceText, string CardPriceText);
