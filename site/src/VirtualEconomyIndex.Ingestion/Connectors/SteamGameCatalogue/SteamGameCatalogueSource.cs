using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;

/// <summary>
/// Reads the public <c>market/search/render</c> listing. It uses the HTTP client of the price crawler, so both share one
/// rate limiter, one pause after HTTP 429 and the rule that no cookie is sent.
/// </summary>
public sealed partial class SteamGameCatalogueSource(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<SteamGameCatalogueOptions> optionsMonitor,
    ILogger<SteamGameCatalogueSource> logger) : ISteamGameCatalogueSource
{
    public async Task<SteamGameCataloguePage?> ReadPageAsync(string gameSlug, int offset, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameSlug);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);

        SteamGameCatalogueOptions options = optionsMonitor.CurrentValue;
        if (!options.Enabled
            || !options.Games.TryGetValue(gameSlug, out SteamGameCatalogueGameOptions? game)
            || !game.Enabled
            || string.IsNullOrWhiteSpace(game.SourceGameKey))
        {
            LogSwitchedOff(gameSlug);
            return null;
        }

        string path = string.Create(
            CultureInfo.InvariantCulture,
            $"market/search/render/?appid={Uri.EscapeDataString(game.SourceGameKey)}&norender=1&start={offset}&count={options.PageSize}&sort_column=name&sort_dir=asc&currency=1");

        using HttpClient client = httpClientFactory.CreateClient(SteamCommunityMarketConnector.StaticConnectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        SteamGameCataloguePage page;
        await using (Stream body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
        {
            try
            {
                page = await SteamGameCatalogueResponseParser.ParseAsync(body, offset, options.ImageBaseAddress, cancellationToken).ConfigureAwait(false);
            }
            catch (JsonException exception)
            {
                throw new HttpRequestException("The Steam market listing is not valid JSON.", exception);
            }
        }

        LogPageRead(gameSlug, offset, page.Items.Count, page.SkippedRowCount, page.TotalCount);
        return page;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Steam catalogue of {GameSlug} not read: it is switched off or not configured")]
    private partial void LogSwitchedOff(string gameSlug);

    [LoggerMessage(Level = LogLevel.Information, Message = "Steam catalogue of {GameSlug} at offset {Offset}: {ItemCount} items, {SkippedRowCount} rows skipped, {TotalCount} rows in total")]
    private partial void LogPageRead(string gameSlug, int offset, int itemCount, int skippedRowCount, int totalCount);
}
