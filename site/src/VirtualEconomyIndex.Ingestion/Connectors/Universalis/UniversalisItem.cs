namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>One item of the item list that can be sold on the market board.</summary>
/// <param name="Identifier">The item identifier of the game.</param>
/// <param name="Name">The English name.</param>
/// <param name="CategoryName">The market board category, for example "Metal".</param>
/// <param name="CategoryGroup">The group of that category on the market board: 1 main arms and tools, 2 armor and accessories, 3 items, 4 housing.</param>
/// <param name="HasHighQuality">True when the item also exists in high quality.</param>
/// <param name="ItemLevel">The item level, or null.</param>
/// <param name="ColourHex">The colour of a dye as "#1e1e1e", or null.</param>
/// <param name="IsMetallicColour">True when that colour is metallic.</param>
/// <param name="Picture">The path of its icon in the files of the game, or null.</param>
public sealed record UniversalisItem(int Identifier, string Name, string CategoryName, int CategoryGroup, bool HasHighQuality, int? ItemLevel, string? ColourHex = null, bool IsMetallicColour = false, string? Picture = null);
