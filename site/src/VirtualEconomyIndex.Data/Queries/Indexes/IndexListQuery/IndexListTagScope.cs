#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The identifiers of the listed indexes, which the cache tags are built from.</summary>
internal sealed record IndexListTagScope(IReadOnlyList<short> IndexIdentifiers);
