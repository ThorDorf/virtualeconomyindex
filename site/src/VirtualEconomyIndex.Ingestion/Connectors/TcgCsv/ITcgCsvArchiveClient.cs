namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>The daily price archive of TCGCSV, which starts on 8 February 2024. A day never changes, so each is read once.</summary>
public interface ITcgCsvArchiveClient
{
    /// <summary>The market prices of the wanted card games on a day by category, or null when the source has no file for it.</summary>
    /// <param name="day">The day to read. Its file holds every card game, so it is asked for once for all of them.</param>
    /// <param name="categories">The numbers of the card games at TCGplayer.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    Task<ILookup<int, TcgCsvPrice>?> GetPricesAsync(DateOnly day, IReadOnlyCollection<int> categories, CancellationToken cancellationToken);
}
