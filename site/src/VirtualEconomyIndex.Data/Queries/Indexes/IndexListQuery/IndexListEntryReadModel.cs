#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>
/// One live index. The 24 hour change compares <see cref="CurrentValue"/> with <see cref="PreviousCloseValue"/>; the 7 and
/// 30 day changes compare it with the final daily value dated 7 and 30 days before today. A change is <c>null</c> when
/// either value is missing or the earlier value is zero. <see cref="Sparkline"/> holds at most 90 final daily values in
/// ascending date order.
/// </summary>
public sealed record IndexListEntryReadModel(
    short Identifier,
    string Slug,
    string Name,
    string? GameSlug,
    decimal? CurrentValue,
    DateTime? CurrentValueAtUtc,
    decimal? PreviousCloseValue,
    decimal? Change24HoursPercent,
    decimal? Change7DaysPercent,
    decimal? Change30DaysPercent,
    IReadOnlyList<SparklinePointReadModel> Sparkline)
{
    public string? GameName { get; init; }

    /// <summary>The currency of the prices of its items; US dollars for a game without one of its own.</summary>
    public string? CurrencyCode { get; init; }

    public decimal Divisor { get; init; }

    public int ConstituentCount { get; init; }

    /// <summary>The first constituents by weight that have a picture.</summary>
    public IReadOnlyList<IndexListConstituentReadModel> Constituents { get; init; } = [];
}

/// <summary>One item an index holds, as far as a list of indexes shows it.</summary>
public sealed record IndexListConstituentReadModel(string SourceKey, decimal Units, string ImageSourceUrl);
