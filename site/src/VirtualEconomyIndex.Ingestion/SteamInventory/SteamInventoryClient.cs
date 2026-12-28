using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;
using Polly.Timeout;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>
/// Reads <c>/inventory/{identifier}/{application}/{context}</c> and the public profile document <c>/id/{name}/?xml=1</c>.
/// Neither the profile nor its content is ever logged.
/// </summary>
public sealed partial class SteamInventoryClient(
    IHttpClientFactory httpClientFactory,
    ConnectorRateLimiterRegistry limiters,
    ConnectorPauseRegistry pauses,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<SteamInventoryOptions> options,
    ILogger<SteamInventoryClient> logger) : ISteamInventoryClient
{
    public const string ConnectorName = "SteamInventory";

    private const string PublicProfile = "public";

    public async Task<SteamInventoryFetchResult> FetchAsync(string steamIdentifier, string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(steamIdentifier);
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            throw new ArgumentException($"SteamInventory:Games:{gameSlug} is not configured.", nameof(gameSlug));
        }

        var quantities = new Dictionary<string, int>(StringComparer.Ordinal);
        var versions = new Dictionary<(string Name, string Version, string Icon), int>();
        var address = string.Create(
            CultureInfo.InvariantCulture,
            $"inventory/{Uri.EscapeDataString(steamIdentifier)}/{game.ApplicationIdentifier}/{game.ContextIdentifier}?l=english&count={options.Value.PageSize}");
        var status = await ReadAsync(
            async token =>
            {
                string? cursor = null;
                for (var pageNumber = 1; pageNumber <= options.Value.MaximumPages; pageNumber++)
                {
                    using var response = await SendAsync(cursor is null ? address : address + "&start_assetid=" + Uri.EscapeDataString(cursor), token);
                    if (!response.IsSuccessStatusCode)
                    {
                        return ToStatus(response.StatusCode);
                    }

                    await using var stream = await response.Content.ReadAsStreamAsync(token);
                    var page = await JsonSerializer.DeserializeAsync<SteamInventoryPage>(stream, cancellationToken: token);
                    if (page is not { Success: 1 })
                    {
                        return SteamInventoryStatus.SourceUnavailable;
                    }

                    SteamInventoryPageLines.Add(page, quantities, versions);
                    if (page.MoreItems == 0 || string.IsNullOrEmpty(page.LastAssetIdentifier))
                    {
                        break;
                    }

                    cursor = page.LastAssetIdentifier;
                }

                return SteamInventoryStatus.Done;
            },
            cancellationToken);

        return new SteamInventoryFetchResult(
            status,
            status == SteamInventoryStatus.Done ? quantities.Select(pair => new SteamInventoryLine(pair.Key, pair.Value)).ToList() : [])
        {
            Versions = status == SteamInventoryStatus.Done ? [.. versions.Select(pair => new SteamInventoryVersionLine(pair.Key.Name, pair.Key.Version, pair.Key.Icon, pair.Value))] : [],
        };
    }

    public async Task<SteamProfileLookupResult> ResolveProfileNameAsync(string profileName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(profileName);

        string? identifier = null;
        var status = await ReadAsync(
            async token =>
            {
                using var response = await SendAsync("id/" + Uri.EscapeDataString(profileName) + "/?xml=1", token);
                if (!response.IsSuccessStatusCode)
                {
                    return ToStatus(response.StatusCode);
                }

                await using var stream = await response.Content.ReadAsStreamAsync(token);
                using var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true, DtdProcessing = DtdProcessing.Prohibit });
                var document = await XDocument.LoadAsync(reader, LoadOptions.None, token);
                identifier = document.Root?.Element("steamID64")?.Value;

                // An unknown name is answered with status 200 and an error element.
                if (string.IsNullOrEmpty(identifier))
                {
                    return SteamInventoryStatus.NotFound;
                }

                // Nobody but its friends can see the inventory of a profile that is not public: do not ask for it.
                return document.Root?.Element("privacyState")?.Value is null or PublicProfile
                    ? SteamInventoryStatus.Done
                    : SteamInventoryStatus.PrivateInventory;
            },
            cancellationToken);

        return new SteamProfileLookupResult(status, status == SteamInventoryStatus.Done ? identifier : null);
    }

    public async Task<SteamInventoryOverviewResult> ReadOverviewAsync(string? steamIdentifier, string? profileName, CancellationToken cancellationToken)
    {
        var address = steamIdentifier is null ? "id/" + Uri.EscapeDataString(profileName ?? string.Empty) : "profiles/" + Uri.EscapeDataString(steamIdentifier);
        List<string> gameSlugs = [];
        var status = await ReadAsync(
            async token =>
            {
                using var response = await SendAsync(address + "/inventory/", token);
                if (!response.IsSuccessStatusCode)
                {
                    return ToStatus(response.StatusCode);
                }

                var page = await response.Content.ReadAsStringAsync(token);
                if (page.Length == 0)
                {
                    // Over its limit Steam answers this page with status 200 and nothing in it.
                    pauses.RecordBlockedResponse(ConnectorName, null, connectorOptions.Get(ConnectorName).Backoff);
                    return SteamInventoryStatus.SourceUnavailable;
                }

                var games = InventoryGamesPattern().Match(page);
                if (!games.Success)
                {
                    // The profile itself is hidden: Steam shows it in place of the inventory.
                    return page.Contains("private_profile", StringComparison.Ordinal) ? SteamInventoryStatus.PrivateInventory
                        : page.Contains("The specified profile could not be found", StringComparison.Ordinal) ? SteamInventoryStatus.NotFound
                        : SteamInventoryStatus.SourceUnavailable;
                }

                steamIdentifier ??= OwnerPattern().Match(page) is { Success: true } owner ? owner.Groups[1].Value : null;
                if (steamIdentifier is null)
                {
                    return SteamInventoryStatus.SourceUnavailable;
                }

                gameSlugs = ReadGames(games.Groups[1].Value);
                return gameSlugs.Count == 0 && page.Contains("inventory is currently private", StringComparison.Ordinal)
                    ? SteamInventoryStatus.PrivateInventory
                    : SteamInventoryStatus.Done;
            },
            cancellationToken);

        return new SteamInventoryOverviewResult(status, status == SteamInventoryStatus.Done ? steamIdentifier : null, gameSlugs);
    }

    [GeneratedRegex(@"g_rgAppContextData = ([\[{].*[\]}]);")]
    private static partial Regex InventoryGamesPattern();

    [GeneratedRegex(@"SetSteamId\( '(7656[0-9]{13})' \)")]
    private static partial Regex OwnerPattern();

    /// <summary>The page holds an object by application, or an empty list when there is nothing to see.</summary>
    private List<string> ReadGames(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind != JsonValueKind.Object
            ? []
            : [.. options.Value.Games
                .Select(game => (
                    game.Key,
                    Count: document.RootElement.TryGetProperty(game.Value.ApplicationIdentifier.ToString(CultureInfo.InvariantCulture), out var found)
                        && found.TryGetProperty("asset_count", out var count) && count.TryGetInt32(out var number) ? number : 0))
                .Where(game => game.Count > 0)
                .OrderByDescending(game => game.Count)
                .Select(game => game.Key)];
    }

    /// <summary>Steam answers 401 or 403 for an inventory that is not public, depending on the profile.</summary>
    private static SteamInventoryStatus ToStatus(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => SteamInventoryStatus.PrivateInventory,
        HttpStatusCode.NotFound => SteamInventoryStatus.NotFound,
        _ => SteamInventoryStatus.SourceUnavailable,
    };

    private async Task<HttpResponseMessage> SendAsync(string address, CancellationToken cancellationToken)
    {
        // Steam's pace is slower than the time limit of one attempt. So wait for the turn here (zero permits wait and take nothing),
        // or the attempt would run out of time before Steam was asked.
        using var turn = await limiters.For(ConnectorName).AcquireAsync(0, cancellationToken);
        return await httpClientFactory.CreateClient(ConnectorName).GetAsync(new Uri(address, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    private async Task<SteamInventoryStatus> ReadAsync(Func<CancellationToken, Task<SteamInventoryStatus>> read, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.MaximumReadSeconds));
        try
        {
            return await read(limit.Token);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or ConnectorPausedException or JsonException or XmlException or IOException or BrokenCircuitException or TimeoutRejectedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // The message of an exception can hold the address, and with it the profile.
            var reason = exception.GetType().Name;
            LogUnavailable(reason);
            return SteamInventoryStatus.SourceUnavailable;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "A Steam inventory could not be read: {Reason}.")]
    private partial void LogUnavailable(string reason);
}
