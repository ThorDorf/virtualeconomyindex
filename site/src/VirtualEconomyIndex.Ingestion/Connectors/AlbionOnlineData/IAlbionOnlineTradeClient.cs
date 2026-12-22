using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>Reads the past trades of Albion Online.</summary>
public interface IAlbionOnlineTradeClient
{
    /// <summary>
    /// The daily trades of some items in all cities from <paramref name="firstDay"/> on, by identifier with the enchantment. The source
    /// keeps about half a year. An item without trades is missing.
    /// </summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> GetDailySeriesAsync(
        IReadOnlyList<string> itemIdentifiers, DateOnly firstDay, CancellationToken cancellationToken);
}
