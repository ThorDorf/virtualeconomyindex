#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>One final daily value of an index.</summary>
internal sealed record IndexListQueryValueRow(short IndexIdentifier, DateTime PeriodStartUtc, decimal Value);
