#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The item and game of a variant, which give the cache tags of its history.</summary>
internal sealed record PriceHistoryCacheScope(int ItemIdentifier, short GameIdentifier);
