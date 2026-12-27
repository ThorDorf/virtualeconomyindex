namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One kind of item in a game: the first level of its categories, and how many items it holds.</summary>
public sealed record AllItemsCategoryReadModel(string Path, string Name, int Count);
