using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>
/// Fetches the public Steam news feed of a game through the named client <c>SteamNewsFeed</c> (rate limit, pause and
/// resilience handlers from <c>AddConnectorHttpClient</c>). It sends no key, no cookie and no <c>Authorization</c>
/// header. A disabled connector or a game without a configured source makes no request and returns an empty list.
/// </summary>
public sealed partial class SteamNewsFeedClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<GameUpdateSourcesOptions> sourceOptions,
    ILogger<SteamNewsFeedClient> logger) : IGameNewsFeedSource
{
    public const string ConnectorName = "SteamNewsFeed";

    public async Task<IReadOnlyList<GameNewsPost>> GetLatestAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameSlug);

        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            LogDisabled(ConnectorName);
            return [];
        }

        if (!sourceOptions.CurrentValue.Sources.TryGetValue(gameSlug, out GameUpdateSourceOptions? source))
        {
            return [];
        }

        HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        using HttpResponseMessage response = await client.GetAsync(source.NewsFeedUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);
        SteamNewsFeedParseResult result = await SteamNewsFeedResponseParser.ParseAsync(content, source.OfficialFeedNames, cancellationToken);
        LogFetched(gameSlug, result.Posts.Count, result.SkippedCount);
        return result.Posts;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Connector {ConnectorName} is disabled; no news was requested.")]
    private partial void LogDisabled(string connectorName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Steam news for {GameSlug}: {OfficialPostCount} official posts, {SkippedCount} malformed items skipped.")]
    private partial void LogFetched(string gameSlug, int officialPostCount, int skippedCount);
}
