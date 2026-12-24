namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Items of a game that stand together in the chosen order, over all pages.</summary>
/// <param name="FirstCharacter">In the order of names: the character their names start with; null in the order of prices.</param>
/// <param name="PriceMagnitude">In the order of prices: <see cref="AllItemsPrice.MagnitudeOf"/> of their prices; null for items without a price and in the order of names.</param>
/// <param name="Count">How many there are.</param>
public sealed record AllItemsPageGroupReadModel(string? FirstCharacter, int? PriceMagnitude, int Count);
