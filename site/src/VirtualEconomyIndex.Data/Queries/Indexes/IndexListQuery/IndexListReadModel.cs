#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The live indexes, ordered by identifier.</summary>
public sealed record IndexListReadModel(IReadOnlyList<IndexListEntryReadModel> Indexes);
