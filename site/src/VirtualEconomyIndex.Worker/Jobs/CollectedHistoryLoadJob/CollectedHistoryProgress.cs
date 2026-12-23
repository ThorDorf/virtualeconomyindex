using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

/// <summary>How far each file is loaded, kept as JSON in a <c>job_state</c> row, so that a file is loaded once and not after every start.</summary>
internal sealed class CollectedHistoryProgress
{
    private static readonly JsonSerializerOptions SerialiserOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

    public Dictionary<string, CollectedHistoryFileProgress> Files { get; set; } = new(StringComparer.Ordinal);

    public CollectedHistoryFileProgress For(string fileName, long length)
    {
        // A file that was replaced under the same name starts again.
        if (!Files.TryGetValue(fileName, out var progress) || progress.Length != length)
        {
            progress = new CollectedHistoryFileProgress { Length = length };
            Files[fileName] = progress;
        }

        return progress;
    }

    /// <summary>Forgets the files of earlier releases, so that the row does not grow.</summary>
    public void KeepOnly(IReadOnlyCollection<string> fileNames)
    {
        foreach (var name in Files.Keys.Except(fileNames, StringComparer.Ordinal).ToList())
        {
            Files.Remove(name);
        }
    }

    public string Serialise() => JsonSerializer.Serialize(this, SerialiserOptions);

    /// <summary>Reads the row; unreadable progress starts again, which only repeats writes.</summary>
    public static CollectedHistoryProgress Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new CollectedHistoryProgress();
        }

        try
        {
            return JsonSerializer.Deserialize<CollectedHistoryProgress>(text) ?? new CollectedHistoryProgress();
        }
        catch (JsonException)
        {
            return new CollectedHistoryProgress();
        }
    }
}

/// <summary>The progress of one file.</summary>
internal sealed class CollectedHistoryFileProgress
{
    public long Length { get; set; }

    /// <summary>Items read in the current reading of the file.</summary>
    public int ReadCount { get; set; }

    /// <summary>Those of them that the catalogue has.</summary>
    public int MatchedCount { get; set; }

    /// <summary>Readings that ended; one that found none of the first items does not count.</summary>
    public int AttemptCount { get; set; }

    public DateTime? NextAttemptAtUtc { get; set; }

    public bool IsLoaded { get; set; }

    /// <summary>The last variant whose missing graph was drawn in the current pass.</summary>
    public int DrawnVariantIdentifier { get; set; }

    /// <summary>Passes over the missing graphs that ended.</summary>
    public int DrawAttemptCount { get; set; }

    public DateTime? NextDrawAtUtc { get; set; }

    /// <summary>True once (nearly) every loaded series has met a price of our own, so that its graph could be drawn.</summary>
    public bool IsDrawn { get; set; }
}
