#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One daily close.</summary>
public sealed record ItemPriceListCloseReadModel(DateOnly Date, decimal Price);
