namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// The outcome of one step of a background job (architecture section 2.3). A step must finish before
/// <see cref="JobStepContext.DeadlineUtc"/>. A step may be repeated with the same <see cref="SavedState"/>
/// after a recycle, so every write must be idempotent (decision TECH-4).
/// A <see cref="SavedState"/> longer than <see cref="MaximumSavedStateLength"/> characters, and a result that is not
/// complete but has no saved state, are rejected with <see cref="ArgumentException"/>.
/// </summary>
/// <param name="IsComplete">True: the run is finished. False: call again with <see cref="SavedState"/>.</param>
/// <param name="SavedState">Opaque text, usually JSON, at most <see cref="MaximumSavedStateLength"/> characters.</param>
/// <param name="ProcessedCount">Units of work processed in this step.</param>
/// <param name="FailedCount">Units of work that failed in this step.</param>
/// <param name="RemainingCount">The job's own estimate of the backlog, shown on <c>/owner/status/</c>.</param>
/// <param name="Summary">One line that describes the step.</param>
public sealed record JobStepResult(
    bool IsComplete,
    string? SavedState,
    int ProcessedCount,
    int FailedCount,
    int? RemainingCount,
    string Summary)
{
    /// <summary>The length of the <c>job_state.saved_state</c> value the runner accepts (architecture section 2.3).</summary>
    public const int MaximumSavedStateLength = 4000;

    public string? SavedState { get; init; } = ValidateSavedState(IsComplete, SavedState);

    /// <summary>The run is finished; the runner clears the saved state.</summary>
    public static JobStepResult Completed(int processedCount, int failedCount, string summary)
    {
        return new JobStepResult(true, null, processedCount, failedCount, null, summary);
    }

    /// <summary>The run is not finished; the runner stores <paramref name="savedState"/> and calls the job again with it.</summary>
    public static JobStepResult Continue(string savedState, int processedCount, int failedCount, int? remainingCount, string summary)
    {
        return new JobStepResult(false, savedState, processedCount, failedCount, remainingCount, summary);
    }

    private static string? ValidateSavedState(bool isComplete, string? savedState)
    {
        if (savedState is not null && savedState.Length > MaximumSavedStateLength)
        {
            throw new ArgumentException(
                $"The saved state has {savedState.Length} characters; at most {MaximumSavedStateLength} are allowed.",
                nameof(savedState));
        }

        if (!isComplete && string.IsNullOrWhiteSpace(savedState))
        {
            throw new ArgumentException(
                "A step that does not complete its run must return the saved state to continue from.",
                nameof(savedState));
        }

        return savedState;
    }
}
