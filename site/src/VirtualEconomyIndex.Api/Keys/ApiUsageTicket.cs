namespace VirtualEconomyIndex.Api.Keys;

/// <summary>One counted request: its key (null without one), its day and how many requests the key has left that day.</summary>
public sealed record ApiUsageTicket(long? Key, DateOnly Day, long Left);
