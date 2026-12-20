using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Http;

public sealed class ConnectorHttpPipelineTests
{
    private static readonly ConnectorFetchContext FetchContext = new("cs2", "730", PipelineTestContext.StartTime.UtcDateTime, [], null);

    private static string FragmentUserAgent() =>
        new ConfigurationBuilder().AddJsonFile(PipelineTestContext.SharedFragmentPath).Build()["Ingestion:UserAgent"]!;

    [Fact]
    public async Task UserAgentIsSentOnEveryRequest()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        IMarketplaceConnector connector = context.Provider.GetRequiredService<IMarketplaceConnector>();

        await foreach (MarketplaceObservation _ in connector.FetchAsync(FetchContext, CancellationToken.None))
        {
        }

        await foreach (MarketplaceObservation _ in connector.FetchAsync(FetchContext, CancellationToken.None))
        {
        }

        Assert.Equal(2, context.Handler.Requests.Count);
        Assert.All(context.Handler.Requests, request => Assert.Equal(FragmentUserAgent(), request.UserAgent));
        Assert.Equal(new Uri("https://api.example.test/v1/prices"), context.Handler.Requests[0].RequestUri);
    }

    [Fact]
    public async Task BrotliResponseIsDecompressed()
    {
        const string body = "[{\"market_hash_name\":\"AK-47 | Redline (Field-Tested)\"}]";
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Task<string> serving = ServeOneBrotliResponseAsync(listener, body);

        using PipelineTestContext context = PipelineTestContext.Create(
            new Dictionary<string, string?> { ["Connectors:Example:BaseAddress"] = $"http://127.0.0.1:{port}/" },
            replacePrimaryHandler: false);
        using HttpClient client = context.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(new Uri("prices", UriKind.Relative));
        string received = await response.Content.ReadAsStringAsync();
        string requestHead = await serving;

        Assert.Equal(body, received);
        Assert.Contains("br", AcceptEncodingOf(requestHead), StringComparison.Ordinal);
        Assert.Contains($"User-Agent: {FragmentUserAgent()}", requestHead, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RateLimiterDelaysTheSecondRequest()
    {
        using PipelineTestContext context = PipelineTestContext.Create(new Dictionary<string, string?>
        {
            ["Connectors:Example:RateLimit:TokenLimit"] = "1",
            ["Connectors:Example:RateLimit:TokensPerPeriod"] = "1",
            // The token comes back on a timer that starts with the limiter, not with the first request. Five seconds keep the
            // 300 millisecond check below clear of that refill even on a slow runner.
            ["Connectors:Example:RateLimit:PeriodSeconds"] = "5",
        });
        using HttpClient client = context.CreateClient();

        using HttpResponseMessage first = await client.GetAsync(new Uri("prices", UriKind.Relative));
        Task<HttpResponseMessage> second = client.GetAsync(new Uri("prices", UriKind.Relative));
        await Task.Delay(TimeSpan.FromMilliseconds(300));

        Assert.False(second.IsCompleted);
        Assert.Single(context.Handler.Requests);

        using HttpResponseMessage secondResponse = await second.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Equal(2, context.Handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    public async Task ServerErrorIsRetriedAtMostThreeTimes(HttpStatusCode statusCode)
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ => new HttpResponseMessage(statusCode);
        using HttpClient client = context.CreateClient();

        using HttpResponseMessage response = await context.SendAdvancingTimeAsync(client);

        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal(4, context.Handler.Requests.Count);
    }

    [Fact]
    public async Task ServerErrorFollowedBySuccessIsRetried()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        int calls = 0;
        context.Handler.Respond = _ => Interlocked.Increment(ref calls) == 1
            ? new HttpResponseMessage(HttpStatusCode.BadGateway)
            : new HttpResponseMessage(HttpStatusCode.OK);
        using HttpClient client = context.CreateClient();

        using HttpResponseMessage response = await context.SendAdvancingTimeAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, context.Handler.Requests.Count);
    }

    [Fact]
    public async Task RetryWaitsForRetryAfterOfServiceUnavailable()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        int calls = 0;
        context.Handler.Respond = _ =>
        {
            if (Interlocked.Increment(ref calls) > 1)
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            HttpResponseMessage response = new(HttpStatusCode.ServiceUnavailable);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(40));
            return response;
        };
        using HttpClient client = context.CreateClient();

        Task<HttpResponseMessage> sending = client.GetAsync(new Uri("prices", UriKind.Relative));
        for (int second = 0; second < 39; second++)
        {
            context.TimeProvider.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(1);
        }

        Assert.Single(context.Handler.Requests);

        using HttpResponseMessage response = await context.CompleteAdvancingTimeAsync(sending);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, context.Handler.Requests.Count);
    }

    [Fact]
    public async Task NotFoundIsNotRetried()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.NotFound);
        using HttpClient client = context.CreateClient();

        using HttpResponseMessage response = await context.SendAdvancingTimeAsync(client);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single(context.Handler.Requests);
        Assert.False(context.PauseRegistry.IsPaused(ExampleConnector.StaticConnectorName, out _));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task TooManyRequestsIsNotRetriedAndPauses(HttpStatusCode statusCode)
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ => new HttpResponseMessage(statusCode);
        using HttpClient client = context.CreateClient();

        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(() => context.SendAdvancingTimeAsync(client));

        Assert.Single(context.Handler.Requests);
        Assert.Equal(ExampleConnector.StaticConnectorName, exception.ConnectorName);
        Assert.Equal((int)statusCode, exception.StatusCode);
        DateTime expectedResumeAtUtc = PipelineTestContext.StartTime.UtcDateTime.AddSeconds(new ConnectorBackoffOptions().InitialPauseSeconds);
        Assert.Equal(expectedResumeAtUtc, exception.ResumeAtUtc);
        Assert.True(context.PauseRegistry.IsPaused(ExampleConnector.StaticConnectorName, out DateTime resumeAtUtc));
        Assert.Equal(expectedResumeAtUtc, resumeAtUtc);
        Assert.Equal(DateTimeKind.Utc, resumeAtUtc.Kind);
    }

    [Fact]
    public async Task ConnectorFetchAfterTooManyRequestsSendsExactlyOneRequest()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        IMarketplaceConnector connector = context.Provider.GetRequiredService<IMarketplaceConnector>();

        await Assert.ThrowsAsync<ConnectorPausedException>(async () =>
        {
            await foreach (MarketplaceObservation _ in connector.FetchAsync(FetchContext, CancellationToken.None))
            {
            }
        });

        Assert.Single(context.Handler.Requests);
    }

    [Fact]
    public async Task PauseHonoursRetryAfter()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ =>
        {
            HttpResponseMessage response = new(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(120));
            return response;
        };
        using HttpClient client = context.CreateClient();

        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(() => context.SendAdvancingTimeAsync(client));

        Assert.Equal(PipelineTestContext.StartTime.UtcDateTime.AddSeconds(120), exception.ResumeAtUtc);
        Assert.Single(context.Handler.Requests);
    }

    [Fact]
    public async Task PauseHonoursRetryAfterAsDate()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        DateTimeOffset retryAt = PipelineTestContext.StartTime.AddMinutes(45);
        context.Handler.Respond = _ =>
        {
            HttpResponseMessage response = new(HttpStatusCode.Forbidden);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(retryAt);
            return response;
        };
        using HttpClient client = context.CreateClient();

        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(() => context.SendAdvancingTimeAsync(client));

        Assert.Equal(retryAt.UtcDateTime, exception.ResumeAtUtc);
    }

    [Fact]
    public async Task PauseDoublesUpToTheMaximum()
    {
        using PipelineTestContext context = PipelineTestContext.Create(new Dictionary<string, string?>
        {
            ["Connectors:Example:Backoff:InitialPauseSeconds"] = "900",
            ["Connectors:Example:Backoff:MaximumPauseSeconds"] = "21600",
        });
        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        using HttpClient client = context.CreateClient();
        int[] expectedPauseSeconds = [900, 1800, 3600, 7200, 14400, 21600, 21600];

        foreach (int expectedSeconds in expectedPauseSeconds)
        {
            DateTime nowUtc = context.TimeProvider.GetUtcNow().UtcDateTime;
            ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(
                () => client.GetAsync(new Uri("prices", UriKind.Relative)));

            Assert.Equal(nowUtc.AddSeconds(expectedSeconds), exception.ResumeAtUtc);
            context.TimeProvider.Advance(exception.ResumeAtUtc - nowUtc + TimeSpan.FromSeconds(1));
        }

        Assert.Equal(expectedPauseSeconds.Length, context.Handler.Requests.Count);
    }

    [Fact]
    public async Task RequestDuringPauseSendsNothing()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        using HttpClient client = context.CreateClient();
        ConnectorPausedException first = await Assert.ThrowsAsync<ConnectorPausedException>(
            () => client.GetAsync(new Uri("prices", UriKind.Relative)));
        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK);

        context.TimeProvider.Advance(TimeSpan.FromSeconds(60));
        ConnectorPausedException duringPause = await Assert.ThrowsAsync<ConnectorPausedException>(
            () => client.GetAsync(new Uri("prices", UriKind.Relative)));

        Assert.Single(context.Handler.Requests);
        Assert.Null(duringPause.StatusCode);
        Assert.Equal(first.ResumeAtUtc, duringPause.ResumeAtUtc);

        context.TimeProvider.Advance(first.ResumeAtUtc - context.TimeProvider.GetUtcNow().UtcDateTime);
        using HttpResponseMessage afterPause = await client.GetAsync(new Uri("prices", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, afterPause.StatusCode);
        Assert.Equal(2, context.Handler.Requests.Count);
    }

    [Fact]
    public async Task SuccessResetsThePause()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        using HttpClient client = context.CreateClient();
        int initialPauseSeconds = new ConnectorBackoffOptions().InitialPauseSeconds;

        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        ConnectorPausedException first = await Assert.ThrowsAsync<ConnectorPausedException>(
            () => client.GetAsync(new Uri("prices", UriKind.Relative)));
        context.TimeProvider.Advance(TimeSpan.FromSeconds(initialPauseSeconds));
        ConnectorPausedException second = await Assert.ThrowsAsync<ConnectorPausedException>(
            () => client.GetAsync(new Uri("prices", UriKind.Relative)));
        Assert.Equal(first.ResumeAtUtc.AddSeconds(initialPauseSeconds * 2), second.ResumeAtUtc);
        context.TimeProvider.Advance(TimeSpan.FromSeconds(initialPauseSeconds * 2));

        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK);
        using (HttpResponseMessage success = await client.GetAsync(new Uri("prices", UriKind.Relative)))
        {
            Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        }

        Assert.False(context.PauseRegistry.IsPaused(ExampleConnector.StaticConnectorName, out _));

        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        DateTime nowUtc = context.TimeProvider.GetUtcNow().UtcDateTime;
        ConnectorPausedException afterReset = await Assert.ThrowsAsync<ConnectorPausedException>(
            () => client.GetAsync(new Uri("prices", UriKind.Relative)));

        Assert.Equal(nowUtc.AddSeconds(initialPauseSeconds), afterReset.ResumeAtUtc);
    }

    [Fact]
    public async Task PauseOfOneConnectorDoesNotPauseAnother()
    {
        using PipelineTestContext context = PipelineTestContext.Create();
        context.Handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        using HttpClient client = context.CreateClient();

        await Assert.ThrowsAsync<ConnectorPausedException>(() => client.GetAsync(new Uri("prices", UriKind.Relative)));

        Assert.True(context.PauseRegistry.IsPaused(ExampleConnector.StaticConnectorName, out _));
        Assert.False(context.PauseRegistry.IsPaused("Other", out DateTime otherResumeAtUtc));
        Assert.Equal(default, otherResumeAtUtc);
    }

    [Fact]
    public void ConnectorIsRegisteredOnceAsSingletonAndAsMarketplaceConnector()
    {
        using PipelineTestContext context = PipelineTestContext.Create();

        ExampleConnector connector = context.Provider.GetRequiredService<ExampleConnector>();
        IMarketplaceConnector marketplaceConnector = Assert.Single(context.Provider.GetServices<IMarketplaceConnector>());

        Assert.Same(connector, marketplaceConnector);
        Assert.Same(connector, context.Provider.GetRequiredService<ExampleConnector>());
        Assert.Equal("https://api.example.test/v1/", context.Provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get("Example").BaseAddress);
    }

    [Fact]
    public void SharedFragmentBindsAndValidates()
    {
        using PipelineTestContext context = PipelineTestContext.Create();

        IngestionOptions options = context.Provider.GetRequiredService<IOptions<IngestionOptions>>().Value;

        Assert.StartsWith("VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/methodology/data-sources/;", options.UserAgent, StringComparison.Ordinal);
        Assert.Equal(1000, options.RateLimiterQueueLimit);
        Assert.Equal(3, options.Resilience.MaximumRetryAttempts);
        Assert.Equal(2, options.Resilience.RetryBaseDelaySeconds);
        Assert.Equal(30, options.Resilience.AttemptTimeoutSeconds);
        Assert.Equal(120, options.Resilience.TotalTimeoutSeconds);
        Assert.Equal(0.5, options.Resilience.CircuitBreakerFailureRatio);
        Assert.Equal(60, options.Resilience.CircuitBreakerSamplingDurationSeconds);
        Assert.Equal(5, options.Resilience.CircuitBreakerMinimumThroughput);
        Assert.Equal(300, options.Resilience.CircuitBreakerBreakDurationSeconds);
    }

    [Fact]
    public void EmptyUserAgentFailsValidation()
    {
        using PipelineTestContext context = PipelineTestContext.Create(new Dictionary<string, string?> { ["Ingestion:UserAgent"] = string.Empty });

        Assert.Throws<OptionsValidationException>(() => context.Provider.GetRequiredService<IOptions<IngestionOptions>>().Value);
    }

    [Fact]
    public void InvalidResilienceValueFailsValidation()
    {
        using PipelineTestContext context = PipelineTestContext.Create(new Dictionary<string, string?> { ["Ingestion:Resilience:AttemptTimeoutSeconds"] = "0" });

        Assert.Throws<OptionsValidationException>(() => context.Provider.GetRequiredService<IOptions<IngestionOptions>>().Value);
    }

    private static string AcceptEncodingOf(string requestHead)
    {
        foreach (string line in requestHead.Split("\r\n"))
        {
            if (line.StartsWith("Accept-Encoding:", StringComparison.OrdinalIgnoreCase))
            {
                return line;
            }
        }

        return string.Empty;
    }

    private static async Task<string> ServeOneBrotliResponseAsync(TcpListener listener, string body)
    {
        using TcpClient connection = await listener.AcceptTcpClientAsync();
        NetworkStream stream = connection.GetStream();

        StringBuilder head = new();
        byte[] buffer = new byte[4096];
        while (!head.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
        {
            int read = await stream.ReadAsync(buffer);
            if (read == 0)
            {
                break;
            }

            head.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }

        byte[] compressed;
        using (MemoryStream compressedStream = new())
        {
            using (BrotliStream brotli = new(compressedStream, CompressionLevel.Optimal, leaveOpen: true))
            {
                await brotli.WriteAsync(Encoding.UTF8.GetBytes(body));
            }

            compressed = compressedStream.ToArray();
        }

        string responseHead =
            "HTTP/1.1 200 OK\r\n" +
            "Content-Type: application/json\r\n" +
            "Content-Encoding: br\r\n" +
            $"Content-Length: {compressed.Length}\r\n" +
            "Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(responseHead));
        await stream.WriteAsync(compressed);
        await stream.FlushAsync();
        return head.ToString();
    }
}
