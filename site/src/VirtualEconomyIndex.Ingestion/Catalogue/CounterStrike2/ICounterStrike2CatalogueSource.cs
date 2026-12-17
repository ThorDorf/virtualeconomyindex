namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>Supplies the Counter-Strike 2 catalogue as one typed snapshot (architecture section 5.4).</summary>
public interface ICounterStrike2CatalogueSource
{
    /// <summary>
    /// Returns the catalogue downloaded now when the source is enabled and the download is valid; otherwise the last good
    /// copy kept on disk. Throws <see cref="CatalogueUnavailableException"/> when neither exists.
    /// </summary>
    Task<CounterStrike2CatalogueSnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
}
