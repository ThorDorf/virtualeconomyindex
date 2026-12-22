namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The variant whose prices are those of the container; the changes are <c>null</c> without a reference price.</summary>
public sealed record ContainerPageDefaultVariantReadModel(int Identifier, string Slug, decimal? ChangePercent24Hours, decimal? ChangePercent30Days);
