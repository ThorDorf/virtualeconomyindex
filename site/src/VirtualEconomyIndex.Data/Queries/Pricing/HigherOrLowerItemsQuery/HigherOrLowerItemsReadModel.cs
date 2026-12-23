#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="GameIdentifier">The game of the items.</param>
/// <param name="PriceDate">The day whose prices the items carry.</param>
/// <param name="Items">The items, highest listed or traded value first.</param>
public sealed record HigherOrLowerItemsReadModel(short GameIdentifier, DateOnly PriceDate, IReadOnlyList<HigherOrLowerItemReadModel> Items);
