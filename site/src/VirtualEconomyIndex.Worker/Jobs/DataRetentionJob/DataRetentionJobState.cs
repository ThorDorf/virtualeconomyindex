using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

/// <summary>What <c>DataRetentionJob</c> keeps in <c>job_state</c> between steps: the rule it is working on and the totals so far.</summary>
internal sealed class DataRetentionJobState
{
    public int RuleIndex { get; set; }

    public string? TableName { get; set; }

    public Dictionary<string, int> DeletedCounts { get; set; } = [];

    public List<string> FailedTables { get; set; } = [];

    public static DataRetentionJobState Parse(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return new DataRetentionJobState();
        }

        try
        {
            return JsonSerializer.Deserialize<DataRetentionJobState>(savedState) ?? new DataRetentionJobState();
        }
        catch (JsonException)
        {
            // Unreadable state: start again; every delete is idempotent.
            return new DataRetentionJobState();
        }
    }

    public string Serialize()
    {
        return JsonSerializer.Serialize(this);
    }
}
