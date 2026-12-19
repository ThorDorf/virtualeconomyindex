using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Keeps the last snapshot in memory between <c>/jobs/run</c> calls (singleton), so a run that continues from its saved
/// state fetches the snapshot again only when the application was recycled or the cache holds another content hash.
/// </summary>
public sealed class CatalogueSnapshotCache
{
    private CounterStrike2CatalogueSnapshot? snapshot;

    /// <summary>The cached snapshot when it has <paramref name="contentHash"/>; otherwise null.</summary>
    public CounterStrike2CatalogueSnapshot? Get(string contentHash)
    {
        var cached = Volatile.Read(ref snapshot);
        return cached is not null && string.Equals(cached.ContentHash, contentHash, StringComparison.Ordinal) ? cached : null;
    }

    public void Set(CounterStrike2CatalogueSnapshot value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Volatile.Write(ref snapshot, value);
    }

    /// <summary>Drops the snapshot when a run completed, so the memory is given back.</summary>
    public void Clear() => Volatile.Write(ref snapshot, null);
}
