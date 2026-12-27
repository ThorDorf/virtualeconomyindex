#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The first day with a daily close; a record, because the cache treats null as not found.</summary>
internal sealed record PriceHistoryFirstDay(DateOnly? Day);
