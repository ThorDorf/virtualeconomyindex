#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>A page of items; <paramref name="TotalCount"/> counts all pages.</summary>
public sealed record PublicPriceListReadModel(IReadOnlyList<PublicItemReadModel> Items, int TotalCount);
