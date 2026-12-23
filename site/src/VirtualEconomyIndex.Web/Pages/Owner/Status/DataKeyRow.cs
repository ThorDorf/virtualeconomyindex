namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>One account with a free key and its use of the data interface in the last <c>Api:FreeKey:BusyWindowDays</c> days.</summary>
public sealed record DataKeyRow(string Name, DateTime CreatedAtUtc, DateOnly? LastUsedOn, long RequestCount, long RefusedCount, int BusyDays);
