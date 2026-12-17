using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// Bound from <c>Ingestion:Resilience</c>: retries, timeouts and the circuit breaker of every connector client
/// (architecture section 5.1).
/// </summary>
public sealed class ConnectorResilienceOptions
{
    [Range(1, 100)]
    public int MaximumRetryAttempts { get; set; } = 3;

    /// <summary>First retry delay; later delays grow exponentially, with jitter.</summary>
    [Range(1, 3600)]
    public int RetryBaseDelaySeconds { get; set; } = 2;

    [Range(1, 3600)]
    public int AttemptTimeoutSeconds { get; set; } = 30;

    [Range(1, 86400)]
    public int TotalTimeoutSeconds { get; set; } = 120;

    [Range(0.01, 1.0)]
    public double CircuitBreakerFailureRatio { get; set; } = 0.5;

    [Range(1, 86400)]
    public int CircuitBreakerSamplingDurationSeconds { get; set; } = 60;

    [Range(2, int.MaxValue)]
    public int CircuitBreakerMinimumThroughput { get; set; } = 5;

    [Range(1, 86400)]
    public int CircuitBreakerBreakDurationSeconds { get; set; } = 300;
}
