#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>A final daily value and its date.</summary>
public sealed record IndexPageCloseReadModel(decimal Value, DateOnly Date);
