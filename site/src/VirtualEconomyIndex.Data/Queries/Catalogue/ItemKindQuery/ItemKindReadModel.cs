namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One item with its kind. Price and listed value (in United States dollars) belong to its default variant.</summary>
public sealed record ItemKindReadModel(string Name, string PagePath, string ImageSourceUrl, string Kind, decimal Price, decimal ListedValue);
