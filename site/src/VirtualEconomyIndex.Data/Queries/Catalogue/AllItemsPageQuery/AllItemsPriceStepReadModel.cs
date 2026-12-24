namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>How many items have a price of this step of ten, see <see cref="AllItemsPrice.MagnitudeOf"/>; without a magnitude, how many have no price.</summary>
public sealed record AllItemsPriceStepReadModel(int? Magnitude, int Count);
