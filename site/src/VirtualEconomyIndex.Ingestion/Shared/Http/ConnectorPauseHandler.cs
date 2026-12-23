using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// Outermost handler of a connector client. After HTTP 429 or 403 it pauses the connector and throws
/// <see cref="ConnectorPausedException"/>; while the pause lasts it throws the same exception without sending
/// anything (data sources section 1.2 rule 3).
/// </summary>
public sealed partial class ConnectorPauseHandler(
    string connectorName,
    ConnectorPauseRegistry pauseRegistry,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    TimeProvider timeProvider,
    ILogger<ConnectorPauseHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (pauseRegistry.IsPaused(connectorName, out DateTime activeResumeAtUtc))
        {
            throw new ConnectorPausedException(connectorName, activeResumeAtUtc, statusCode: null);
        }

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        ConnectorBackoffOptions backoff = connectorOptions.Get(connectorName).Backoff;
        if (response.StatusCode is HttpStatusCode.TooManyRequests || (response.StatusCode is HttpStatusCode.Forbidden && backoff.PauseOnForbidden))
        {
            int statusCode = (int)response.StatusCode;
            TimeSpan? retryAfter = ReadRetryAfter(response);
            response.Dispose();

            DateTime resumeAtUtc = pauseRegistry.RecordBlockedResponse(connectorName, retryAfter, backoff);
            LogConnectorPaused(connectorName, statusCode, resumeAtUtc);
            throw new ConnectorPausedException(connectorName, resumeAtUtc, statusCode);
        }

        if (response.IsSuccessStatusCode)
        {
            pauseRegistry.RecordSuccess(connectorName);
        }

        return response;
    }

    private TimeSpan? ReadRetryAfter(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter is not { } retryAfter)
        {
            return null;
        }

        if (retryAfter.Delta is { } delta)
        {
            return delta;
        }

        if (retryAfter.Date is { } date)
        {
            TimeSpan untilDate = date - timeProvider.GetUtcNow();
            return untilDate > TimeSpan.Zero ? untilDate : null;
        }

        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Connector {ConnectorName} received HTTP {StatusCode} and is paused until {ResumeAtUtc:O}.")]
    private partial void LogConnectorPaused(string connectorName, int statusCode, DateTime resumeAtUtc);
}
