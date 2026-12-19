#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>
/// Statistics of the index. A change is the current value against the final daily close dated that many days before the
/// current date (percent, 4 decimals); it is <c>null</c> when the index has no current value or no close on that date.
/// The all-time figures are over the final daily values (ties: the earliest date).
/// </summary>
public sealed record IndexPageStatisticsReadModel(
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    decimal? ChangePercent1Year,
    decimal? AllTimeHighValue,
    DateOnly? AllTimeHighDate,
    decimal? AllTimeLowValue,
    DateOnly? AllTimeLowDate,
    int ConstituentCount,
    DateOnly? LastRebalanceDate,
    int DailyCloseCount);
