#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The reference price at the end of a day in Coordinated Universal Time.</summary>
public sealed record PublicCloseReadModel(DateOnly Date, decimal Close);
