using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>Reads the items of the EVE Online market and their daily trades.</summary>
public interface IEveItemClient
{
    /// <summary>Every item in a market group. One request per group, about two thousand.</summary>
    Task<IReadOnlyList<EveItem>> GetItemsAsync(CancellationToken cancellationToken);

    /// <summary>The published days of one item in the region of a trade hub, about a year; empty for an item the source does not know there.</summary>
    Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken);
}
