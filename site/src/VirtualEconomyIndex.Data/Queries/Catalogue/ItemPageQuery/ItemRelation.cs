namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One group of <see cref="ItemRelations"/>: the source keys of the items, the closest first.</summary>
internal sealed record ItemRelation(ItemPageRelatedItemGroup Group, IReadOnlyList<string> SourceKeys);
