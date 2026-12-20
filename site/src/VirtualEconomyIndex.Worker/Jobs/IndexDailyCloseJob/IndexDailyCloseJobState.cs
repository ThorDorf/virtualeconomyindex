using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// Where a run stopped when its step budget ran out: the day being closed, the last index done, the identifiers of the indexes that failed so far and the closes written.
/// Kept in <c>job_state</c> as JSON.
/// </summary>
internal sealed record IndexDailyCloseJobState(DateOnly Day, short LastIndexIdentifier, IReadOnlyList<string> FailedIndexes, int ClosedCount)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public string Serialize() => JsonSerializer.Serialize(this, SerializerOptions);

    /// <summary>The saved state, or null when there is none or it cannot be read (the run then starts again, which is idempotent).</summary>
    public static IndexDailyCloseJobState? Read(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<IndexDailyCloseJobState>(savedState, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
