namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The cheapest or most expensive item of a collection.</summary>
public sealed record CollectionPagePricedItemReadModel(string Name, string Slug, PriceReadModel Price);
