namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One tile of the market map.</summary>
/// <param name="Name">The item name.</param>
/// <param name="Path">Its served page.</param>
/// <param name="ImageKey">The picture address of the catalogue.</param>
/// <param name="ChangeText">The change over the chosen range as printed, or null when it is not known.</param>
/// <param name="Step">The colour: 0 for no change, 1 to 3 for a rise and -1 to -3 for a fall; null when the change is not known.</param>
/// <param name="Tint">The colour of the picture, used while no change is known.</param>
/// <param name="PriceText">The price as printed, or null to leave it out.</param>
public sealed record MarketMapTile(string Name, string Path, string? ImageKey, string? ChangeText, int? Step, string Tint, string? PriceText = null);
