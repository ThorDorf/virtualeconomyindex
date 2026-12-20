using System.Diagnostics.Metrics;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.Crawlers;
using VirtualEconomyIndex.Web.Seo.CrawlerLogging;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerLogging;

[Collection("CrawlerRequestLogMeter")]
public sealed class CrawlerRequestLogMiddlewareTests
{
    private const string GooglebotUserAgent = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
    private const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0 Safari/537.36";

    [Fact]
    public async Task A_crawler_request_gives_one_entry_and_one_measurement_with_the_final_status_code()
    {
        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var middleware = CreateMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            },
            logger);
        var context = CreateContext("/cs2/items/ak-47-redline/?sort=price", GooglebotUserAgent, "GET");

        using var measurements = new MeasurementRecorder();
        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("Googlebot", entry.Values["CrawlerName"]);
        Assert.Equal("GET", entry.Values["Method"]);
        Assert.Equal("/cs2/items/ak-47-redline/", entry.Values["Path"]);
        Assert.Equal(404, entry.Values["StatusCode"]);
        Assert.IsType<double>(entry.Values["ElapsedMilliseconds"]);

        var counter = Assert.Single(measurements.LongMeasurements, measurement => measurement.Name == CrawlerRequestLogMiddleware.RequestCounterName);
        Assert.Equal(1, counter.Value);
        Assert.Equal("Googlebot", counter.Tags[CrawlerRequestLogMiddleware.CrawlerTag]);
        Assert.Equal(404, counter.Tags[CrawlerRequestLogMiddleware.StatusCodeTag]);

        Assert.Single(measurements.DoubleMeasurements, measurement => measurement.Name == CrawlerRequestLogMiddleware.RequestDurationName);
    }

    [Fact]
    public async Task A_server_error_for_a_crawler_is_logged_as_a_warning()
    {
        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var middleware = CreateMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(CreateContext("/", GooglebotUserAgent, "GET"));

        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Entries).Level);
    }

    [Fact]
    public async Task A_browser_request_is_passed_on_without_measurement_or_log_entry()
    {
        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var reached = false;
        var middleware = CreateMiddleware(
            context =>
            {
                reached = true;
                return Task.CompletedTask;
            },
            logger);

        using var measurements = new MeasurementRecorder();
        await middleware.InvokeAsync(CreateContext("/", BrowserUserAgent, "GET"));

        Assert.True(reached);
        Assert.Empty(logger.Entries);
        Assert.Empty(measurements.LongMeasurements);
        Assert.Empty(measurements.DoubleMeasurements);
    }

    [Fact]
    public async Task When_disabled_a_crawler_request_is_passed_on_without_measurement_or_log_entry()
    {
        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var middleware = CreateMiddleware(_ => Task.CompletedTask, logger, enabled: false);

        using var measurements = new MeasurementRecorder();
        await middleware.InvokeAsync(CreateContext("/", GooglebotUserAgent, "GET"));

        Assert.Empty(logger.Entries);
        Assert.Empty(measurements.LongMeasurements);
    }

    [Fact]
    public async Task The_log_entry_carries_no_query_string_no_address_and_no_user_agent()
    {
        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var middleware = CreateMiddleware(_ => Task.CompletedTask, logger);
        var context = CreateContext("/cs2/?secret=value", GooglebotUserAgent, "GET");
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.7");

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries);
        var text = string.Join(" ", entry.Values.Select(pair => $"{pair.Key}={pair.Value}"));
        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        Assert.DoesNotContain("203.0.113.7", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Mozilla", text, StringComparison.Ordinal);
        Assert.DoesNotContain("?", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_response_status_headers_and_body_are_unchanged_by_the_middleware()
    {
        var middleware = CreateMiddleware(
            async context =>
            {
                context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
                context.Response.Headers[HeaderNames.Location] = "/cs2/";
                context.Response.Headers[HeaderNames.CacheControl] = "public, max-age=60";
                await context.Response.WriteAsync("<html>moved</html>");
            },
            new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>());
        var context = CreateContext("/old/", GooglebotUserAgent, "GET");
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status301MovedPermanently, context.Response.StatusCode);
        Assert.Equal("/cs2/", context.Response.Headers[HeaderNames.Location].ToString());
        Assert.Equal("public, max-age=60", context.Response.Headers[HeaderNames.CacheControl].ToString());
        Assert.Equal(2, context.Response.Headers.Count);
        context.Response.Body.Position = 0;
        Assert.Equal("<html>moved</html>", await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync());
    }

    [Fact]
    public async Task A_crawler_request_that_throws_is_logged_as_a_server_error_and_the_exception_is_rethrown()
    {
        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var middleware = CreateMiddleware(_ => throw new InvalidOperationException("boom"), logger);

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(CreateContext("/", GooglebotUserAgent, "GET")));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal(500, entry.Values["StatusCode"]);
    }

    [Fact]
    public void The_registration_is_at_order_50()
    {
        Assert.Equal(50, new CrawlerRequestLogMiddlewareRegistration().Order);
    }

    private static CrawlerRequestLogMiddleware CreateMiddleware(
        RequestDelegate next,
        CapturingCrawlerLogger<CrawlerRequestLogMiddleware> logger,
        bool enabled = true)
    {
        var options = Options.Create(new CrawlerRequestLogOptions { Enabled = enabled });
        var crawlers = Options.Create(new CrawlerListOptions
        {
            Crawlers = new Dictionary<string, CrawlerDefinitionOptions>(StringComparer.Ordinal)
            {
                ["Googlebot"] = new() { UserAgentToken = "Googlebot" },
            },
        });
        return new CrawlerRequestLogMiddleware(next, new CrawlerUserAgentClassifier(crawlers), options, logger);
    }

    private static DefaultHttpContext CreateContext(string pathAndQuery, string userAgent, string method)
    {
        var context = new DefaultHttpContext();
        var separator = pathAndQuery.IndexOf('?', StringComparison.Ordinal);
        context.Request.Path = separator < 0 ? pathAndQuery : pathAndQuery[..separator];
        context.Request.QueryString = separator < 0 ? QueryString.Empty : new QueryString(pathAndQuery[separator..]);
        context.Request.Method = method;
        context.Request.Headers[HeaderNames.UserAgent] = userAgent;
        return context;
    }

    /// <summary>Listens to the instruments of the crawler log meter for the lifetime of the test.</summary>
    private sealed class MeasurementRecorder : IDisposable
    {
        private readonly MeterListener listener = new();

        public MeasurementRecorder()
        {
            listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == CrawlerRequestLogMiddleware.MeterName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };
            listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
                LongMeasurements.Add(new Measurement<long>(instrument.Name, value, tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value))));
            listener.SetMeasurementEventCallback<double>((instrument, value, tags, state) =>
                DoubleMeasurements.Add(new Measurement<double>(instrument.Name, value, tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value))));
            listener.Start();
        }

        public List<Measurement<long>> LongMeasurements { get; } = [];

        public List<Measurement<double>> DoubleMeasurements { get; } = [];

        public void Dispose() => listener.Dispose();
    }

    private sealed record Measurement<TValue>(string Name, TValue Value, IReadOnlyDictionary<string, object?> Tags);
}
