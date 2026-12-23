namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The dearest item of a top-level category. The price is the reference price of the default variant.</summary>
public sealed record CategoryShowpieceReadModel(string CategoryPath, string Name, string PagePath, string? ImageSourceUrl, decimal Price);
