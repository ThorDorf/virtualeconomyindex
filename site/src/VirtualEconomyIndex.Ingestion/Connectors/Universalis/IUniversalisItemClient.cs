using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>Reads the marketable items of Final Fantasy XIV and their past sales.</summary>
public interface IUniversalisItemClient
{
    /// <summary>Every item that can be sold on the market board, with its name from XIVAPI.</summary>
    Task<IReadOnlyList<UniversalisItem>> GetItemsAsync(CancellationToken cancellationToken);

    /// <summary>The sales per finished day of both qualities of these items in one data centre. An item without a sale is missing.</summary>
    Task<IReadOnlyDictionary<UniversalisItemKey, IReadOnlyList<SourceDailyPoint>>> GetDailySalesAsync(
        string connectorName, IReadOnlyCollection<int> itemIdentifiers, int days, CancellationToken cancellationToken);
}
