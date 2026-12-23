#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>A current reference price under the name Steam's market uses for the version.</summary>
public sealed record NamedPriceReadModel(int VariantIdentifier, string MarketHashName, decimal Price, DateTime CalculatedAtUtc, int MarketplaceCount);
