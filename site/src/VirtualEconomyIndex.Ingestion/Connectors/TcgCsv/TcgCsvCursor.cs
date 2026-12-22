using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>The position of a snapshot preparation, kept in <c>connector_health.resume_cursor</c>.</summary>
/// <param name="Build">The time of the build at the source, as it names it.</param>
/// <param name="NextSet">The position in the list of sets to continue at.</param>
/// <param name="SetCount">The number of sets.</param>
/// <param name="WrittenBytes">Length of the snapshot in preparation; anything after it is from a step that did not finish.</param>
/// <param name="FailedAttempts">Steps in which the next set had no usable answer.</param>
/// <param name="PassedSets">Sets that keep the prices of the former snapshot for that reason.</param>
internal sealed record TcgCsvCursor(string Build, int NextSet, int SetCount, long WrittenBytes, int FailedAttempts = 0, int PassedSets = 0)
{
    public bool IsComplete => NextSet >= SetCount;

    /// <summary>Null when there is no cursor or it cannot be read; the preparation then starts again.</summary>
    public static TcgCsvCursor? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<TcgCsvCursor>(text) is { Build.Length: > 0, NextSet: >= 0, WrittenBytes: >= 0 } cursor ? cursor : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string Serialize() => JsonSerializer.Serialize(this);
}
