using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// The progress of a run that did not finish in one step, kept by the runner in <c>job_state</c> (task ING-020 step 1).
/// </summary>
/// <param name="ContentHash">The content hash of the snapshot being imported; a different snapshot restarts the import.</param>
/// <param name="WasCatalogueEmptyAtStart">Whether the game had no items when the run started.</param>
/// <param name="NextStepOrder">The run continues with the first step whose order is at least this value.</param>
/// <param name="NextBatchIndex">The first batch that step writes.</param>
/// <param name="AnyRowAdded">Whether a finished step or batch of this run added a row.</param>
/// <param name="Counts">Added, changed and unchanged rows per table so far.</param>
public sealed record CatalogueImportJobState(
    string ContentHash,
    bool WasCatalogueEmptyAtStart,
    int NextStepOrder,
    int NextBatchIndex,
    bool AnyRowAdded,
    IReadOnlyList<CatalogueImportCounts> Counts)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public string Serialize() => JsonSerializer.Serialize(this, SerializerOptions);

    /// <summary>Reads a saved state; null when there is none or it cannot be read (the run then starts again).</summary>
    public static CatalogueImportJobState? Deserialize(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<CatalogueImportJobState>(savedState, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Adds the counts of one call of a step to the counts of its table.</summary>
    public CatalogueImportJobState Add(CatalogueImportCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        var merged = Counts.ToList();
        var index = merged.FindIndex(entry => string.Equals(entry.TableName, counts.TableName, StringComparison.Ordinal));
        var total = index < 0
            ? new CatalogueImportCounts(counts.TableName, counts.Added, counts.Changed, counts.Unchanged)
            : new CatalogueImportCounts(
                counts.TableName,
                merged[index].Added + counts.Added,
                merged[index].Changed + counts.Changed,
                merged[index].Unchanged + counts.Unchanged);
        if (index < 0)
        {
            merged.Add(total);
        }
        else
        {
            merged[index] = total;
        }

        return this with { Counts = merged, AnyRowAdded = AnyRowAdded || counts.Added > 0 };
    }
}
