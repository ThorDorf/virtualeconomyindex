#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The statistics of one period, from the daily closes of <c>reference_price_daily</c>. The period is the <paramref name="Days"/>
/// dates after the date <paramref name="Days"/> days before today, up to and including today.
/// </summary>
/// <param name="Days">The length of the period: 7, 30, 90 or 365.</param>
/// <param name="High">The highest daily close of the period.</param>
/// <param name="Low">The lowest daily close of the period.</param>
/// <param name="Average">The average of the daily closes of the period, rounded to 4 decimals.</param>
/// <param name="ChangePercent">Today's close against the close at the start of the period (the date <paramref name="Days"/> days ago); <c>null</c> when either is missing.</param>
/// <param name="HasFullPeriod">True when the variant has a daily row at the start of the period, so the history covers it.</param>
public sealed record VariantPageStatisticsReadModel(
    int Days,
    decimal? High,
    decimal? Low,
    decimal? Average,
    decimal? ChangePercent,
    bool HasFullPeriod);
