namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Items of a game whose names start with the same character, over all pages.</summary>
public sealed record AllItemsPageGroupReadModel(string FirstCharacter, int Count);
