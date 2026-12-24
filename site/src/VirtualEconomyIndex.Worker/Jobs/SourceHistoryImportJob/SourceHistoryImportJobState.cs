using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>
/// The progress of every source, kept as JSON in the runner's saved state while a run is unfinished and in the
/// <see cref="ISourceHistoryImportStore"/> progress row between runs, so that a finished walk or a paused source is not
/// started again from the first variant by the next run.
/// </summary>
internal sealed class SourceHistoryImportJobState
{
    /// <summary>Empty fields are left out: the runner keeps at most 4,000 characters, and every source has an entry per game.</summary>
    private static readonly JsonSerializerOptions Compact = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

    /// <summary>The cohorts the walk order was made from; when a cohort opens, every walk starts again so that its pages come first.</summary>
    public string? CohortKey { get; set; }

    public Dictionary<string, SourceProgress> Sources { get; set; } = new(StringComparer.Ordinal);

    public SourceProgress For(string sourceName)
    {
        if (!Sources.TryGetValue(sourceName, out var progress))
        {
            progress = new SourceProgress();
            Sources[sourceName] = progress;
        }

        return progress;
    }

    /// <summary>The progress of a source in a game besides the main one, kept under <c>&lt;source&gt;:&lt;game slug&gt;</c>.</summary>
    public SourceProgress For(string sourceName, string gameSlug) => For($"{sourceName}:{gameSlug}");

    public string Serialise() => JsonSerializer.Serialize(this, Compact);

    /// <summary>Reads saved state; null for no state. Unreadable state starts again, which only repeats requests.</summary>
    public static SourceHistoryImportJobState? Parse(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SourceHistoryImportJobState>(savedState);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>
/// The progress of one source in one game. The entry of the main game also holds what counts for the whole source: the pause, the
/// time of the next request and the share of the other games.
/// </summary>
internal sealed class SourceProgress
{
    /// <summary>When the window statistics were last imported.</summary>
    public DateTime? StatisticsImportedAtUtc { get; set; }

    /// <summary>Start of the current or last walk over the variants; null before the first.</summary>
    public DateTime? WalkStartedAtUtc { get; set; }

    /// <summary>True when the last walk reached the end; the next starts <c>WalkRestartDays</c> after its start.</summary>
    public bool IsWalkComplete { get; set; }

    /// <summary>The last variant the walk has dealt with; null at the start of a walk.</summary>
    public VariantPosition? Position { get; set; }

    /// <summary>No request before this time, because the source paused the connector.</summary>
    public DateTime? PausedUntilUtc { get; set; }

    /// <summary>Requests without a usable answer since the last good one.</summary>
    public int ConsecutiveFailureCount { get; set; }

    /// <summary>The first variant of those failures and the position before it, to which the walk returns after the rest.</summary>
    public int? FirstFailedVariantIdentifier { get; set; }

    public VariantPosition? PositionBeforeFailures { get; set; }

    /// <summary>The variant the walk last returned to; when it fails again, the walk goes on after it.</summary>
    public int? ReturnedToVariantIdentifier { get; set; }

    /// <summary>When the source's rate limit allows its next request.</summary>
    public DateTime? NextRequestAtUtc { get; set; }

    /// <summary>Requests for the main game since the source's last one for another game.</summary>
    public int MainGameRequestCount { get; set; }

    /// <summary>When the source was last asked for this game; the other games take turns by it.</summary>
    public DateTime? LastRequestAtUtc { get; set; }

    /// <summary>The variant whose request the end of a step cut off once; a second cut skips it.</summary>
    public int? CutOffVariantIdentifier { get; set; }
}

/// <summary>
/// The place of a variant in the walk, compared field by field. Group 0 holds the variants of pages in the open cohort, group 1
/// those of the next cohort, group 2 the default variants that enough marketplaces list, group 3 all others.
/// </summary>
internal sealed record VariantPosition(int Group, bool IsSecondary, decimal Rank, int VariantIdentifier) : IComparable<VariantPosition>
{
    public int CompareTo(VariantPosition? other) => other is null
        ? 1
        : (Group, IsSecondary, Rank, VariantIdentifier).CompareTo((other.Group, other.IsSecondary, other.Rank, other.VariantIdentifier));
}
