namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The key that opens the container; <see cref="ReferencePrice"/> is that of the key's default variant.</summary>
public sealed record ContainerPageKeyReadModel(string Name, string Slug, PriceReadModel? ReferencePrice);
