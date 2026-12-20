using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

/// <summary>
/// Measures a request from a crawler and writes one log entry and one measurement for it. The response is passed on
/// unchanged; the client address and the user-agent string are never logged.
/// </summary>
public sealed partial class CrawlerRequestLogMiddleware
{
    public const string MeterName = "VirtualEconomyIndex.Web.Seo";
    public const string RequestCounterName = "virtualeconomyindex.seo.crawler_requests";
    public const string RequestDurationName = "virtualeconomyindex.seo.crawler_request_duration";
    public const string CrawlerTag = "crawler";
    public const string StatusCodeTag = "status_code";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> Requests =
        Meter.CreateCounter<long>(RequestCounterName, "{request}", "Requests from crawlers that reached the origin.");

    private static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>(RequestDurationName, "ms", "Duration of requests from crawlers that reached the origin.");

    private readonly RequestDelegate next;
    private readonly CrawlerUserAgentClassifier classifier;
    private readonly IOptions<CrawlerRequestLogOptions> options;
    private readonly ILogger<CrawlerRequestLogMiddleware> logger;

    public CrawlerRequestLogMiddleware(
        RequestDelegate next,
        CrawlerUserAgentClassifier classifier,
        IOptions<CrawlerRequestLogOptions> options,
        ILogger<CrawlerRequestLogMiddleware> logger)
    {
        this.next = next;
        this.classifier = classifier;
        this.options = options;
        this.logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var crawlerName = options.Value.Enabled
            ? classifier.Classify(context.Request.Headers[HeaderNames.UserAgent].ToString())
            : null;
        if (crawlerName is null)
        {
            await next(context);
            return;
        }

        var startTimestamp = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        catch (Exception)
        {
            Record(context, crawlerName, StatusCodes.Status500InternalServerError, startTimestamp);
            throw;
        }

        Record(context, crawlerName, context.Response.StatusCode, startTimestamp);
    }

    private void Record(HttpContext context, string crawlerName, int statusCode, long startTimestamp)
    {
        var elapsedMilliseconds = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
        var path = context.Request.Path.ToString();
        var method = context.Request.Method;

        var tags = new KeyValuePair<string, object?>[]
        {
            new(CrawlerTag, crawlerName),
            new(StatusCodeTag, statusCode),
        };
        Requests.Add(1, tags);
        Duration.Record(elapsedMilliseconds, tags);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            LogCrawlerRequestWarning(logger, crawlerName, method, path, statusCode, elapsedMilliseconds);
        }
        else
        {
            LogCrawlerRequestInformation(logger, crawlerName, method, path, statusCode, elapsedMilliseconds);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Crawler request {CrawlerName} {Method} {Path} {StatusCode} {ElapsedMilliseconds}")]
    private static partial void LogCrawlerRequestInformation(
        ILogger logger, string crawlerName, string method, string path, int statusCode, double elapsedMilliseconds);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Crawler request {CrawlerName} {Method} {Path} {StatusCode} {ElapsedMilliseconds}")]
    private static partial void LogCrawlerRequestWarning(
        ILogger logger, string crawlerName, string method, string path, int statusCode, double elapsedMilliseconds);
}
