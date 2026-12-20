using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

/// <summary>
/// The recorder built by hand from fakes: a fixed clock, a fake writer, fake name lookups and recorded address-range files.
/// No network and no database.
/// </summary>
public sealed class CrawlerHitHarness : IDisposable
{
    public const string GooglebotUserAgent = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
    public const string ClaudeBotUserAgent = "Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; ClaudeBot/1.0; +claudebot@anthropic.com)";
    public const string GptBotUserAgent = "Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; GPTBot/1.2; +https://openai.com/gptbot";
    public const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0 Safari/537.36";
    public const string ClaudeAddressRangesUrl = "https://claude.com/crawling/bots.json";
    public const string GptBotAddressRangesUrl = "https://openai.com/gptbot.json";
    public const string CommonCrawlAddressRangesUrl = "https://index.commoncrawl.org/ccbot.json";

    public static readonly IPAddress GooglebotAddress = IPAddress.Parse("66.249.66.1");
    public const string GooglebotHostName = "crawl-66-249-66-1.googlebot.com";

    private readonly ILoggerFactory loggerFactory;
    private CrawlerHitFlusher? flusher;
    private CrawlerHitQueue? queue;
    private CrawlerVerificationCache? cache;

    public CrawlerHitHarness()
    {
        loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
        Dns.AddCrawler(GooglebotAddress, GooglebotHostName);
        HttpClientFactory.Files[ClaudeAddressRangesUrl] = FakeAddressRangesHttpClientFactory.ReadFixture("ClaudeBot-address-ranges-2026-12-19.json");
        HttpClientFactory.Files[GptBotAddressRangesUrl] = FakeAddressRangesHttpClientFactory.ReadFixture("GPTBot-address-ranges-2026-12-19.json");
        HttpClientFactory.Files[CommonCrawlAddressRangesUrl] = FakeAddressRangesHttpClientFactory.ReadFixture("CCBot-address-ranges-2026-12-19.json");
    }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero));

    public FakeCrawlerHitWriter Writer { get; } = new();

    public FakeCrawlerDnsResolver Dns { get; } = new();

    public FakeAddressRangesHttpClientFactory HttpClientFactory { get; } = new();

    public FakeHostApplicationLifetime Lifetime { get; } = new();

    public CapturingLoggerProvider Logs { get; } = new();

    /// <summary>
    /// The recorder options. The flush interval is so long that no request starts a background flush, so a test that
    /// advances the clock flushes only where it calls <c>FlushAsync</c>; tests of the interval set it themselves.
    /// </summary>
    public CrawlerHitRecorderOptions RecorderOptions { get; } = new() { FlushIntervalSeconds = int.MaxValue };

    public CrawlerListOptions CrawlerList { get; } = CreateCrawlerList();

    public CrawlerHitQueue Queue => queue ??= new CrawlerHitQueue(Options.Create(RecorderOptions));

    public CrawlerVerificationCache Cache => cache ??= new CrawlerVerificationCache(Options.Create(RecorderOptions), Time);

    public CrawlerHitFlusher Flusher => flusher ??= new CrawlerHitFlusher(
        Queue,
        CreateVerifier(),
        Writer,
        Options.Create(RecorderOptions),
        Time,
        Lifetime,
        loggerFactory.CreateLogger<CrawlerHitFlusher>());

    public static CrawlerListOptions CreateCrawlerList()
    {
        var list = new CrawlerListOptions();
        list.Crawlers["Googlebot"] = new CrawlerDefinitionOptions
        {
            UserAgentToken = "Googlebot",
            VerificationMethod = CrawlerVerificationMethod.ReverseDns,
            HostNameSuffixes = [".googlebot.com", ".google.com"],
        };
        list.Crawlers["ClaudeBot"] = new CrawlerDefinitionOptions
        {
            UserAgentToken = "ClaudeBot",
            VerificationMethod = CrawlerVerificationMethod.AddressRanges,
            AddressRangesUrl = ClaudeAddressRangesUrl,
        };
        list.Crawlers["Claude-SearchBot"] = new CrawlerDefinitionOptions
        {
            UserAgentToken = "Claude-SearchBot",
            VerificationMethod = CrawlerVerificationMethod.AddressRanges,
            AddressRangesUrl = ClaudeAddressRangesUrl,
        };
        list.Crawlers["GPTBot"] = new CrawlerDefinitionOptions
        {
            UserAgentToken = "GPTBot",
            VerificationMethod = CrawlerVerificationMethod.AddressRanges,
            AddressRangesUrl = GptBotAddressRangesUrl,
        };
        list.Crawlers["CCBot"] = new CrawlerDefinitionOptions
        {
            UserAgentToken = "CCBot",
            VerificationMethod = CrawlerVerificationMethod.AddressRanges,
            AddressRangesUrl = CommonCrawlAddressRangesUrl,
        };
        list.Crawlers["Open-Bot"] = new CrawlerDefinitionOptions { UserAgentToken = "Open-Bot", VerificationMethod = CrawlerVerificationMethod.None };
        return list;
    }

    public CrawlerUserAgentClassifier CreateClassifier() => new(Options.Create(CrawlerList));

    public CrawlerVerifier CreateVerifier() => new(
        Options.Create(CrawlerList),
        Cache,
        new ReverseDnsCrawlerVerification(Dns),
        new AddressRangeCrawlerVerification(
            HttpClientFactory,
            Options.Create(RecorderOptions),
            Time,
            loggerFactory.CreateLogger<AddressRangeCrawlerVerification>()));

    public CrawlerHitRecorderMiddleware CreateMiddleware(RequestDelegate next) =>
        new(next, CreateClassifier(), Queue, Flusher, Time);

    public static DefaultHttpContext CreateContext(string pathAndQuery, string userAgent, IPAddress? address)
    {
        var context = new DefaultHttpContext();
        var questionMark = pathAndQuery.IndexOf('?', StringComparison.Ordinal);
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = questionMark < 0 ? pathAndQuery : pathAndQuery[..questionMark];
        context.Request.QueryString = questionMark < 0 ? QueryString.Empty : new QueryString(pathAndQuery[questionMark..]);
        context.Request.Headers[HeaderNames.UserAgent] = userAgent;
        context.Connection.RemoteIpAddress = address;
        context.Response.Body = new MemoryStream();
        return context;
    }

    /// <summary>Runs one request through the middleware with a handler that answers the status code and the body text.</summary>
    public async Task RequestAsync(string pathAndQuery, string userAgent, IPAddress? address, int statusCode = StatusCodes.Status200OK, string body = "<html></html>")
    {
        var middleware = CreateMiddleware(async context =>
        {
            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsync(body);
        });
        await middleware.InvokeAsync(CreateContext(pathAndQuery, userAgent, address));
    }

    public IEnumerable<CrawlerHitAggregate> AllAggregates => Writer.AddCalls.SelectMany(call => call);

    public void Dispose()
    {
        Lifetime.Dispose();
        HttpClientFactory.Dispose();
        loggerFactory.Dispose();
    }
}
