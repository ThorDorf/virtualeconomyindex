namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A collection of the item. <see cref="IsPageServed"/> is true when it has a page that is not <c>Hidden</c>.</summary>
public sealed record ItemPageCollectionReadModel(string Name, string Slug, bool IsPageServed);
