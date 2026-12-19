using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Address-range verification: the address lies in a prefix of the JSON list at the crawler's <c>AddressRangesUrl</c>
/// (<c>{"prefixes": [{"ipv4Prefix": "..."}, {"ipv6Prefix": "..."}]}</c>). Each list is downloaded through the named client
/// <see cref="HttpClientName"/> at most every <c>CrawlerLogs:Recorder:AddressRangesRefreshHours</c> and kept in memory;
/// the last good list stays in use when a download or parse fails.
/// </summary>
public sealed partial class AddressRangeCrawlerVerification(
    IHttpClientFactory httpClientFactory,
    IOptions<CrawlerHitRecorderOptions> options,
    TimeProvider timeProvider,
    ILogger<AddressRangeCrawlerVerification> logger)
{
    public const string HttpClientName = "CrawlerAddressRanges";

    private readonly ConcurrentDictionary<string, AddressRangeList> lists = new(StringComparer.Ordinal);

    public async Task<CrawlerVerificationAttempt> VerifyAsync(
        string crawlerName,
        CrawlerDefinitionOptions definition,
        IPAddress address,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(address);

        var url = definition.AddressRangesUrl ?? string.Empty;
        var list = lists.GetOrAdd(url, _ => new AddressRangeList());
        await RefreshIfDueAsync(crawlerName, url, list, cancellationToken);

        var networks = list.Networks;
        if (networks is null)
        {
            return CrawlerVerificationAttempt.LookupFailed;
        }

        return networks.Any(network => network.Contains(address))
            ? CrawlerVerificationAttempt.Verified
            : CrawlerVerificationAttempt.Rejected;
    }

    /// <summary>Reads the prefixes of a vendor's list, or returns null when the text is not in that format.</summary>
    public static IReadOnlyList<IPNetwork>? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("prefixes", out var prefixes)
                || prefixes.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var networks = new List<IPNetwork>();
            foreach (var prefix in prefixes.EnumerateArray())
            {
                if (prefix.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                var text = ReadPrefix(prefix, "ipv4Prefix") ?? ReadPrefix(prefix, "ipv6Prefix");
                if (text is null || !IPNetwork.TryParse(text, out var network))
                {
                    return null;
                }

                networks.Add(network);
            }

            return networks.Count == 0 ? null : networks;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadPrefix(JsonElement prefix, string propertyName) =>
        prefix.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private async Task RefreshIfDueAsync(string crawlerName, string url, AddressRangeList list, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var refreshInterval = TimeSpan.FromHours(options.Value.AddressRangesRefreshHours);
        if (list.LastAttemptUtc is { } lastAttempt && now - lastAttempt < refreshInterval)
        {
            return;
        }

        list.LastAttemptUtc = now;
        try
        {
            using var client = httpClientFactory.CreateClient(HttpClientName);
            var text = await client.GetStringAsync(new Uri(url, UriKind.Absolute), cancellationToken);
            var networks = Parse(text);
            if (networks is null)
            {
                LogListUnreadable(logger, crawlerName);
                return;
            }

            list.Networks = networks;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogDownloadFailed(logger, crawlerName, exception);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "The address-range list of {CrawlerName} is not in the expected format; the last good list stays in use.")]
    private static partial void LogListUnreadable(ILogger logger, string crawlerName);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "The address-range list of {CrawlerName} could not be downloaded; the last good list stays in use.")]
    private static partial void LogDownloadFailed(ILogger logger, string crawlerName, Exception exception);

    private sealed class AddressRangeList
    {
        public IReadOnlyList<IPNetwork>? Networks { get; set; }

        public DateTimeOffset? LastAttemptUtc { get; set; }
    }
}
