#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>What buyers paid for an item over some days: for one unit on average, and for all units together.</summary>
public sealed record SoldValueReadModel(decimal AveragePrice, decimal TotalValue);
