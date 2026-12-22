#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The closing reference price of one day. <see cref="IsReconstructed"/> is true for a day of the backcast (decision DATA-10).</summary>
public sealed record PurchaseHistoryDayReadModel(DateOnly Date, decimal Close, bool IsReconstructed);
