namespace VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;

/// <summary>Reads the item list of a Steam game page by page.</summary>
public interface ISteamGameCatalogueSource
{
    /// <summary>
    /// Reads the page that starts at <paramref name="offset"/> (0 starts a pass). The caller saves
    /// <see cref="SteamGameCataloguePage.NextOffset"/> after each page, so a pass can go on in a later job step. Returns
    /// null, without a request, when the game is switched off or not configured.
    /// </summary>
    /// <exception cref="Shared.ConnectorPausedException">Steam answered HTTP 429 or 403, or the pause still lasts.</exception>
    /// <exception cref="HttpRequestException">The answer failed or was unusable; the same offset can be read again.</exception>
    Task<SteamGameCataloguePage?> ReadPageAsync(string gameSlug, int offset, CancellationToken cancellationToken);
}
