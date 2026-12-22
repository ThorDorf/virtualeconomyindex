#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The game of a price list, cached on its own because the cache tags need its identifier.</summary>
internal sealed record ItemPriceListGame(short Identifier, string Name);
