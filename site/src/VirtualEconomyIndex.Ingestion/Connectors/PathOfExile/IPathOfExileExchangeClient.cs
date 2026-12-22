namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>The published trades of the currency exchanges of Path of Exile and Path of Exile 2, one full hour per request.</summary>
public interface IPathOfExileExchangeClient
{
    /// <summary>The trades of the league configured for <paramref name="connectorName"/> in the hour that starts at <paramref name="startsAtUtc"/>; null while the source has not published it.</summary>
    Task<PathOfExileHour?> GetHourAsync(string connectorName, DateTime startsAtUtc, CancellationToken cancellationToken);
}
