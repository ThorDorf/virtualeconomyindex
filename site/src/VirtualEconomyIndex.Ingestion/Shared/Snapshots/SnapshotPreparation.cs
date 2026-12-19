namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// The answer of <see cref="ISnapshotPreparingConnector.PrepareSnapshotAsync"/> (architecture section 5.1). A
/// <see cref="ResumeCursor"/> longer than <see cref="MaximumResumeCursorLength"/> characters, or a negative
/// <see cref="CompletedUnits"/>, is rejected with <see cref="ArgumentException"/>, also in a <c>with</c> expression.
/// </summary>
/// <param name="Status">Whether the staged snapshot is complete.</param>
/// <param name="ResumeCursor">Every position the connector needs to continue, stored in <c>connector_health.resume_cursor</c>.</param>
/// <param name="CompletedUnits">Units of the preparation done so far, for example bytes.</param>
/// <param name="TotalUnits">Units of the whole preparation, when known.</param>
/// <param name="Summary">One line that describes the progress, for example <c>downloading 120 of 462 MB</c>.</param>
public sealed record SnapshotPreparation(
    SnapshotPreparationStatus Status,
    string? ResumeCursor,
    long CompletedUnits,
    long? TotalUnits,
    string Summary)
{
    /// <summary>The length of <c>connector_health.resume_cursor</c> (<c>VARCHAR(500)</c>, data model section 2.6).</summary>
    public const int MaximumResumeCursorLength = 500;

    public string? ResumeCursor { get; init => field = ValidateResumeCursor(value); } = ValidateResumeCursor(ResumeCursor);

    public long CompletedUnits { get; init => field = ValidateCompletedUnits(value); } = ValidateCompletedUnits(CompletedUnits);

    private static string? ValidateResumeCursor(string? resumeCursor)
    {
        if (resumeCursor is not null && resumeCursor.Length > MaximumResumeCursorLength)
        {
            throw new ArgumentException(
                $"The resume cursor has {resumeCursor.Length} characters; at most {MaximumResumeCursorLength} are allowed.",
                nameof(resumeCursor));
        }

        return resumeCursor;
    }

    private static long ValidateCompletedUnits(long completedUnits)
    {
        if (completedUnits < 0)
        {
            throw new ArgumentException($"The completed units are {completedUnits}; they cannot be negative.", nameof(completedUnits));
        }

        return completedUnits;
    }
}
