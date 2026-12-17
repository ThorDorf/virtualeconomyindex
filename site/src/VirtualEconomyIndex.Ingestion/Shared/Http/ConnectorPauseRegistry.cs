namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// In-memory pause state of every connector after HTTP 429 or 403 (data sources section 1.2 rule 3).
/// The state is lost when IIS recycles the application, which costs at most one extra request.
/// </summary>
public sealed class ConnectorPauseRegistry(TimeProvider timeProvider)
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, PauseState> states = new(StringComparer.Ordinal);

    /// <summary>True while the connector's pause has not yet ended; <paramref name="resumeAtUtc"/> is then its end.</summary>
    public bool IsPaused(string connectorName, out DateTime resumeAtUtc)
    {
        ArgumentNullException.ThrowIfNull(connectorName);
        DateTime nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        lock (gate)
        {
            if (states.TryGetValue(connectorName, out PauseState? state) && state.ResumeAtUtc > nowUtc)
            {
                resumeAtUtc = state.ResumeAtUtc;
                return true;
            }
        }

        resumeAtUtc = default;
        return false;
    }

    /// <summary>
    /// Records a 429 or 403 response and returns the end of the new pause: <paramref name="retryAfter"/>, or
    /// <see cref="ConnectorBackoffOptions.InitialPauseSeconds"/> when it is absent, doubled for every earlier
    /// consecutive 429 or 403 and capped at <see cref="ConnectorBackoffOptions.MaximumPauseSeconds"/>. A pause is
    /// never shorter than the <paramref name="retryAfter"/> the source asked for.
    /// </summary>
    internal DateTime RecordBlockedResponse(string connectorName, TimeSpan? retryAfter, ConnectorBackoffOptions backoff)
    {
        ArgumentNullException.ThrowIfNull(connectorName);
        ArgumentNullException.ThrowIfNull(backoff);

        TimeSpan maximumPause = TimeSpan.FromSeconds(backoff.MaximumPauseSeconds);
        TimeSpan basePause = retryAfter is { } requested && requested > TimeSpan.Zero
            ? requested
            : TimeSpan.FromSeconds(backoff.InitialPauseSeconds);
        DateTime nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        lock (gate)
        {
            if (!states.TryGetValue(connectorName, out PauseState? state))
            {
                state = new PauseState();
                states[connectorName] = state;
            }

            state.ConsecutiveBlockedResponses++;

            TimeSpan pause = basePause;
            for (int repeat = 1; repeat < state.ConsecutiveBlockedResponses && pause < maximumPause; repeat++)
            {
                pause += pause;
            }

            if (pause > maximumPause)
            {
                pause = maximumPause;
            }

            if (retryAfter is { } minimum && pause < minimum)
            {
                pause = minimum;
            }

            state.ResumeAtUtc = nowUtc + pause;
            return state.ResumeAtUtc;
        }
    }

    /// <summary>Records a successful response: the next 429 or 403 starts again from the initial pause.</summary>
    internal void RecordSuccess(string connectorName)
    {
        ArgumentNullException.ThrowIfNull(connectorName);
        lock (gate)
        {
            states.Remove(connectorName);
        }
    }

    private sealed class PauseState
    {
        public int ConsecutiveBlockedResponses { get; set; }

        public DateTime ResumeAtUtc { get; set; }
    }
}
