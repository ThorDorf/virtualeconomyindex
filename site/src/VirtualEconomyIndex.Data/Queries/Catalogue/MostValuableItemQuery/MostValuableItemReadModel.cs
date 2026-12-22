namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The most valuable item of a category, with the reference price of its default variant.</summary>
public sealed record MostValuableItemReadModel(string CategoryPath, string Name, decimal Price);
