namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>The published trades of the currency exchange of Path of Exile, one full hour per request.</summary>
public interface IPathOfExileExchangeClient
{
    /// <summary>The trades of the configured league in the hour that starts at <paramref name="startsAtUtc"/>; null while the source has not published it.</summary>
    Task<PathOfExileHour?> GetHourAsync(DateTime startsAtUtc, CancellationToken cancellationToken);
}
