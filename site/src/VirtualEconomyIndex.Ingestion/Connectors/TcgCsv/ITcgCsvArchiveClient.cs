namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>The daily price archive of TCGCSV, which starts on 8 February 2024. A day never changes, so each is read once.</summary>
public interface ITcgCsvArchiveClient
{
    /// <summary>The market prices of the card game on a day, or null when the source has no file for it.</summary>
    Task<IReadOnlyList<TcgCsvPrice>?> GetPricesAsync(DateOnly day, CancellationToken cancellationToken);
}
