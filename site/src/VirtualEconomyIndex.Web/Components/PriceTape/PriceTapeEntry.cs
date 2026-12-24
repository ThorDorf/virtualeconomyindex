namespace VirtualEconomyIndex.Web.Components.PriceTape;

/// <summary>One price of the moving bar.</summary>
public sealed record PriceTapeEntry(string Name, string Path, string ImageKey, string PriceText, decimal? ChangePercent);
