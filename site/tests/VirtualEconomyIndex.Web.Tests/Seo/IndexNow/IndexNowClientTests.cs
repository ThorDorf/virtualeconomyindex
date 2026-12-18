using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.IndexNow;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Seo.IndexNow;

public sealed class IndexNowClientTests
{
    private const string Key = "0123456789abcdef0123456789abcdef";
    private const string PublicOrigin = "https://virtualeconomyindex.com";
    private const string EndpointAddress = "https://api.indexnow.org/indexnow";

    [Fact]
    public async Task Request_body_has_host_key_key_location_and_absolute_urls()
    {
        var handler = new StubHandler(HttpStatusCode.OK);
        var client = CreateClient(handler);

        var result = await client.SubmitAsync(["/cs2/", "/cs2/items/ak-47-redline/"], CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(EndpointAddress, request.Address);
        using var document = JsonDocument.Parse(request.Body);
        var root = document.RootElement;
        Assert.Equal("virtualeconomyindex.com", root.GetProperty("host").GetString());
        Assert.Equal(Key, root.GetProperty("key").GetString());
        Assert.Equal($"{PublicOrigin}/{Key}.txt", root.GetProperty("keyLocation").GetString());
        Assert.Equal(
            [$"{PublicOrigin}/cs2/", $"{PublicOrigin}/cs2/items/ak-47-redline/"],
            root.GetProperty("urlList").EnumerateArray().Select(element => element.GetString()!).ToArray());
        Assert.Equal(new IndexNowResult(2, 200, IndexNowOutcome.Accepted), result);
    }

    [Fact]
    public async Task Paths_are_sent_in_batches_of_the_configured_limit()
    {
        var handler = new StubHandler(HttpStatusCode.Accepted);
        var client = CreateClient(handler, maximumUrlsPerRequest: 2);

        var result = await client.SubmitAsync(["/a/", "/b/", "/c/", "/d/", "/e/"], CancellationToken.None);

        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal([2, 2, 1], handler.Requests.Select(request => CountUrls(request.Body)).ToArray());
        Assert.Equal(new IndexNowResult(5, 202, IndexNowOutcome.Accepted), result);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, IndexNowOutcome.Accepted)]
    [InlineData(HttpStatusCode.Accepted, IndexNowOutcome.Accepted)]
    [InlineData(HttpStatusCode.TooManyRequests, IndexNowOutcome.RetryLater)]
    [InlineData(HttpStatusCode.Forbidden, IndexNowOutcome.KeyRejected)]
    [InlineData(HttpStatusCode.UnprocessableEntity, IndexNowOutcome.KeyRejected)]
    [InlineData(HttpStatusCode.BadRequest, IndexNowOutcome.Failed)]
    [InlineData(HttpStatusCode.InternalServerError, IndexNowOutcome.Failed)]
    public async Task Status_codes_map_to_outcomes(HttpStatusCode statusCode, IndexNowOutcome expected)
    {
        var client = CreateClient(new StubHandler(statusCode));

        var result = await client.SubmitAsync(["/cs2/"], CancellationToken.None);

        Assert.Equal(expected, result.Outcome);
        Assert.Equal((int)statusCode, result.StatusCode);
        Assert.Equal(expected == IndexNowOutcome.Accepted ? 1 : 0, result.SubmittedCount);
    }

    [Fact]
    public async Task Key_rejection_is_logged_at_critical_level()
    {
        var logger = new CapturingLogger();
        var client = CreateClient(new StubHandler(HttpStatusCode.Forbidden), logger: logger);

        await client.SubmitAsync(["/cs2/"], CancellationToken.None);

        Assert.Contains(LogLevel.Critical, logger.Levels);
    }

    [Fact]
    public async Task A_rejected_batch_stops_the_remaining_batches()
    {
        var handler = new StubHandler(HttpStatusCode.TooManyRequests);
        var client = CreateClient(handler, maximumUrlsPerRequest: 1);

        var result = await client.SubmitAsync(["/a/", "/b/"], CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Equal(new IndexNowResult(0, 429, IndexNowOutcome.RetryLater), result);
    }

    [Fact]
    public async Task Disabled_sends_nothing()
    {
        var handler = new StubHandler(HttpStatusCode.OK);
        var client = CreateClient(handler, enabled: false);

        var result = await client.SubmitAsync(["/cs2/"], CancellationToken.None);

        Assert.Empty(handler.Requests);
        Assert.Equal(new IndexNowResult(0, 0, IndexNowOutcome.Disabled), result);
    }

    [Fact]
    public async Task The_only_host_contacted_is_the_configured_endpoint()
    {
        var handler = new StubHandler(HttpStatusCode.OK);
        var client = CreateClient(handler, maximumUrlsPerRequest: 1);

        await client.SubmitAsync(["/a/", "/b/"], CancellationToken.None);

        Assert.All(handler.Requests, request => Assert.Equal("api.indexnow.org", new Uri(request.Address).Host));
    }

    [Fact]
    public void Options_require_a_valid_key_only_when_enabled()
    {
        Assert.Empty(Validate(new IndexNowOptions { Enabled = false, Key = string.Empty }));
        Assert.Empty(Validate(new IndexNowOptions { Enabled = true, Key = Key }));
        Assert.NotEmpty(Validate(new IndexNowOptions { Enabled = true, Key = string.Empty }));
        Assert.NotEmpty(Validate(new IndexNowOptions { Enabled = true, Key = Key.ToUpperInvariant() }));
        Assert.NotEmpty(Validate(new IndexNowOptions { Enabled = true, Key = Key + "0" }));
    }

    private static List<System.ComponentModel.DataAnnotations.ValidationResult> Validate(IndexNowOptions options)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            options, new System.ComponentModel.DataAnnotations.ValidationContext(options), results, validateAllProperties: true);
        return results;
    }

    private static int CountUrls(string body)
    {
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("urlList").GetArrayLength();
    }

    private static IndexNowClient CreateClient(
        StubHandler handler,
        bool enabled = true,
        int maximumUrlsPerRequest = 10000,
        ILogger<IndexNowClient>? logger = null)
    {
        var indexNow = new IndexNowOptions
        {
            Enabled = enabled,
            Key = Key,
            EndpointAddress = EndpointAddress,
            MaximumUrlsPerRequest = maximumUrlsPerRequest,
        };
        var seo = Options.Create(new SeoOptions { PublicOrigin = PublicOrigin });
        return new IndexNowClient(
            new HttpClient(handler),
            new StaticOptionsMonitor(indexNow),
            seo,
            new AbsoluteUrlBuilder(seo),
            logger ?? NullLogger<IndexNowClient>.Instance);
    }

    private sealed record RecordedRequest(HttpMethod Method, string Address, string Body);

    private sealed class StubHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(request.Method, request.RequestUri!.ToString(), body));
            return new HttpResponseMessage(statusCode);
        }
    }

    private sealed class StaticOptionsMonitor(IndexNowOptions value) : IOptionsMonitor<IndexNowOptions>
    {
        public IndexNowOptions CurrentValue => value;

        public IndexNowOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<IndexNowOptions, string?> listener) => null;
    }

    private sealed class CapturingLogger : ILogger<IndexNowClient>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Levels.Add(logLevel);
        }
    }
}
