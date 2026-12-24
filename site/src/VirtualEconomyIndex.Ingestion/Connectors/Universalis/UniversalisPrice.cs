namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The market of one quality of an item in one data centre.</summary>
/// <param name="Key">The item and its quality.</param>
/// <param name="LowestPrice">The lowest price per unit on any world of the data centre, in gil, before the tax the buyer pays, or null when nobody sells it.</param>
/// <param name="UploadedAtUtc">When a player last uploaded the market board of the world with that price, or null when the source does not say.</param>
/// <param name="UnitsSoldPerDay">The average number of units sold per day, or null.</param>
/// <param name="SalePrice">What players paid lately, or for the last one sold, per unit; null when no sale is known.</param>
internal sealed record UniversalisPrice(UniversalisItemKey Key, decimal? LowestPrice, DateTime? UploadedAtUtc, decimal? UnitsSoldPerDay, decimal? SalePrice);
