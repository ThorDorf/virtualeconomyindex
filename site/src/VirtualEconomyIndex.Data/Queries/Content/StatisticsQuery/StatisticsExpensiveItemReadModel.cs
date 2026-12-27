#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>One row of the ranking of the most expensive items.</summary>
public sealed record StatisticsExpensiveItemReadModel(string ItemName, string ItemSlug, string VariantLabel, string VariantSlug, string? ImageSourceUrl, PriceReadModel Price, int MarketplaceCount);
