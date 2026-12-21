using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>What <see cref="MagicTheGatheringCatalogueImportJob"/> saves between two calls of one run.</summary>
/// <param name="NextBatchIndex">The first batch of cards the next call writes.</param>
/// <param name="AnyRowAdded">True when a row was inserted so far, which decides the cache invalidation event.</param>
/// <param name="Counts">Added, changed and unchanged rows so far, per table.</param>
public sealed record MagicTheGatheringCatalogueImportJobState(int NextBatchIndex, bool AnyRowAdded, IReadOnlyList<TableCounts> Counts)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public string Serialize() => JsonSerializer.Serialize(this, SerializerOptions);

    public static MagicTheGatheringCatalogueImportJobState? Deserialize(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MagicTheGatheringCatalogueImportJobState>(savedState, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Adds the counts of one table to the totals.</summary>
    public MagicTheGatheringCatalogueImportJobState Add(TableCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        var merged = Counts.ToList();
        var index = merged.FindIndex(entry => string.Equals(entry.TableName, counts.TableName, StringComparison.Ordinal));
        if (index < 0)
        {
            merged.Add(counts);
        }
        else
        {
            merged[index] = new TableCounts(
                counts.TableName,
                merged[index].Added + counts.Added,
                merged[index].Changed + counts.Changed,
                merged[index].Unchanged + counts.Unchanged);
        }

        return this with { Counts = merged, AnyRowAdded = AnyRowAdded || counts.Added > 0 };
    }
}

/// <summary>Rows added, changed and left unchanged in one table.</summary>
public sealed record TableCounts(string TableName, int Added, int Changed, int Unchanged);
