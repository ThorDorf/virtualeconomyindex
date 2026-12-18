namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A category of the game. <paramref name="Depth"/> is 1 for <c>rifles</c> and 2 for <c>rifles/ak-47</c>.</summary>
public sealed record GameHubCategoryReadModel(string Path, string Name, int ItemCount, int Depth);
