using System.Globalization;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>The result of one calculation of every <c>Live</c> index.</summary>
/// <param name="PeriodStartUtc">The start of the hour the values were stored under.</param>
/// <param name="Outcomes">One entry per <c>Live</c> index, in identifier order.</param>
public sealed record IndexCalculationSummary(DateTime PeriodStartUtc, IReadOnlyList<IndexCalculationOutcome> Outcomes)
{
    /// <summary>Indexes whose value was stored.</summary>
    public int PublishedCount => Outcomes.Count(outcome => outcome.Kind == IndexCalculationOutcomeKind.Published);

    /// <summary>Indexes with constituents or a provider whose value was not published.</summary>
    public int NotPublishedCount => Outcomes.Count(outcome =>
        outcome.Kind is IndexCalculationOutcomeKind.CoverageTooLow or IndexCalculationOutcomeKind.MissingPrice or IndexCalculationOutcomeKind.NoDirectValue);

    /// <summary>Indexes without constituents and without a provider.</summary>
    public int SkippedCount => Outcomes.Count(outcome => outcome.Kind == IndexCalculationOutcomeKind.Skipped);

    /// <summary>One line: the counts, then value and coverage per index.</summary>
    public string Describe()
    {
        var details = Outcomes.Select(outcome => string.Create(
            CultureInfo.InvariantCulture,
            $"{outcome.Slug} {outcome.Kind}{(outcome.Value is { } value ? string.Create(CultureInfo.InvariantCulture, $" {value}") : string.Empty)}{(outcome.CoveragePercent is { } coverage ? string.Create(CultureInfo.InvariantCulture, $" coverage {coverage}%") : string.Empty)}"));
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Hour {PeriodStartUtc:yyyy-MM-dd HH:mm}: {PublishedCount} published, {NotPublishedCount} not published, {SkippedCount} skipped. {string.Join("; ", details)}");
    }
}
