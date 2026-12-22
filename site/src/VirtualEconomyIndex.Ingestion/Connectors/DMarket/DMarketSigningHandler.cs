using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

/// <summary>
/// Adds the three DMarket headers. It is the innermost handler, so a retry and a request that waited for the rate limiter are
/// signed with the time at which they are sent: DMarket refuses a signature older than two minutes.
/// </summary>
internal sealed class DMarketSigningHandler(IOptionsMonitor<ConnectorOptions> connectorOptions, TimeProvider timeProvider) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ConnectorOptions options = connectorOptions.Get(DMarketConnector.StaticConnectorName);
        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.ApiSecret))
        {
            throw new InvalidOperationException(DMarketConnector.MissingCredentialsMessage);
        }

        string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        long unixSeconds = timeProvider.GetUtcNow().ToUnixTimeSeconds();
        Set(request, "X-Api-Key", options.ApiKey.Trim().ToLowerInvariant());
        Set(request, "X-Sign-Date", unixSeconds.ToString(CultureInfo.InvariantCulture));
        Set(request, "X-Request-Sign", DMarketRequestSigner.Sign(request.Method.Method, request.RequestUri!.PathAndQuery, body, unixSeconds, options.ApiSecret));
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>A retry sends the same request object again, so the old value goes first.</summary>
    private static void Set(HttpRequestMessage request, string name, string value)
    {
        request.Headers.Remove(name);
        request.Headers.TryAddWithoutValidation(name, value);
    }
}
