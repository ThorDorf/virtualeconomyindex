namespace VirtualEconomyIndex.Web.Components.ColourWall;

/// <summary>One swatch.</summary>
/// <param name="Name">The name of the colour.</param>
/// <param name="Url">The page of the item.</param>
/// <param name="Price">The price, by which the visitor can order the wall.</param>
/// <param name="PriceText">The price as printed.</param>
/// <param name="Colour">The colour that fills the swatch.</param>
public sealed record ColourWallTile(string Name, string Url, decimal Price, string PriceText, ItemColour Colour);
