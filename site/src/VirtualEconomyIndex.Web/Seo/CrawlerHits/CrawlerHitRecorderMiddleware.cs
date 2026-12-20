using System.Diagnostics;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Puts one entry per crawler request into <see cref="CrawlerHitQueue"/> (decision SEO-8; architecture section 9.7,
/// "Crawler hit recorder"). The request never waits on the database or a name lookup and its response is unchanged.
/// Any other request passes through with no measurement.
/// </summary>
public sealed class CrawlerHitRecorderMiddleware(
    RequestDelegate next,
    CrawlerUserAgentClassifier classifier,
    CrawlerHitQueue queue,
    CrawlerHitFlusher flusher,
    TimeProvider timeProvider)
{
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var crawlerName = classifier.Classify(context.Request.Headers[HeaderNames.UserAgent].ToString());
        if (crawlerName is null)
        {
            await next(context);
            return;
        }

        var requestedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var startTimestamp = Stopwatch.GetTimestamp();
        var originalBody = context.Response.Body;
        var countingBody = new CrawlerResponseByteCountingStream(originalBody);
        context.Response.Body = countingBody;
        var statusCode = StatusCodes.Status500InternalServerError;
        try
        {
            await next(context);
            statusCode = context.Response.StatusCode;
        }
        finally
        {
            context.Response.Body = originalBody;
            Record(context, crawlerName, requestedAtUtc, startTimestamp, statusCode, countingBody.WrittenBytes);
        }
    }

    private void Record(HttpContext context, string crawlerName, DateTime requestedAtUtc, long startTimestamp, int statusCode, long responseBytes)
    {
        var elapsedMilliseconds = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
        var address = context.Connection.RemoteIpAddress;
        if (address is not null && address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        queue.TryEnqueue(new CrawlerHitEntry(
            requestedAtUtc,
            crawlerName,
            address,
            context.Request.Path.ToString(),
            statusCode,
            (int)Math.Min(Math.Round(elapsedMilliseconds, MidpointRounding.AwayFromZero), int.MaxValue),
            responseBytes));
        flusher.StartFlushIfDue();
    }
}
