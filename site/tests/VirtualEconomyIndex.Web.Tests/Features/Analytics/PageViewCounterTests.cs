using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Tests.Features.Analytics;

public sealed class PageViewCounterTests
{
    private const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0 Safari/537.36";
    private const string GooglebotUserAgent = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
    private static readonly DateTimeOffset Start = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 19);

    [Fact]
    public async Task A_public_html_answer_with_status_200_counts_once()
    {
        await using var fixture = await Fixture.StartAsync();

        await fixture.Client.GetAsync("/cs2/");

        Assert.Equal(1, fixture.Store.Peek(Today));
    }

    [Theory]
    [InlineData("/missing/")]
    [InlineData("/data.json")]
    [InlineData("/account/watchlist/")]
    [InlineData("/owner/status/")]
    [InlineData("/api/prices/")]
    [InlineData("/embed/widget/")]
    [InlineData("/health")]
    [InlineData("/style-guide/")]
    public async Task A_404_a_JSON_answer_and_an_excluded_path_do_not_count(string path)
    {
        await using var fixture = await Fixture.StartAsync();

        await fixture.Client.GetAsync(path);

        Assert.Equal(0, fixture.Store.Peek(Today));
    }

    [Fact]
    public async Task A_post_does_not_count()
    {
        await using var fixture = await Fixture.StartAsync();

        await fixture.Client.PostAsync("/cs2/", content: null);

        Assert.Equal(0, fixture.Store.Peek(Today));
    }

    [Fact]
    public async Task A_crawler_user_agent_does_not_count_and_a_browser_does()
    {
        await using var fixture = await Fixture.StartAsync();

        await fixture.Get("/cs2/", GooglebotUserAgent);
        Assert.Equal(0, fixture.Store.Peek(Today));

        await fixture.Get("/cs2/", BrowserUserAgent);
        Assert.Equal(1, fixture.Store.Peek(Today));
    }

    [Fact]
    public async Task An_answer_served_from_the_output_cache_counts()
    {
        await using var fixture = await Fixture.StartAsync();

        await fixture.Client.GetAsync("/cached/");
        await fixture.Client.GetAsync("/cached/");
        await fixture.Client.GetAsync("/cached/");

        Assert.Equal(1, fixture.HandlerCalls("/cached/"));
        Assert.Equal(3, fixture.Store.Peek(Today));
    }

    [Fact]
    public async Task No_cookie_is_added()
    {
        await using var fixture = await Fixture.StartAsync();

        var response = await fixture.Client.GetAsync("/cs2/");

        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task A_day_change_counts_under_the_new_day()
    {
        await using var fixture = await Fixture.StartAsync(flushIntervalSeconds: 1_000_000_000);

        await fixture.Client.GetAsync("/cs2/");
        fixture.Time.SetUtcNow(Start.AddDays(1));
        await fixture.Client.GetAsync("/cs2/");

        Assert.Equal(1, fixture.Store.Peek(Today));
        Assert.Equal(1, fixture.Store.Peek(Today.AddDays(1)));
    }

    [Fact]
    public async Task The_flush_calls_the_writer_with_the_total_and_resets_it()
    {
        await using var fixture = await Fixture.StartAsync();
        for (var index = 0; index < 10; index++)
        {
            await fixture.Client.GetAsync("/cs2/");
        }

        Assert.True(await fixture.Flusher.FlushAsync(CancellationToken.None));

        var call = Assert.Single(fixture.Writer.Calls);
        Assert.Equal((Today, "AllPageViews", 10L), call);
        Assert.Equal(0, fixture.Store.Peek(Today));
    }

    [Fact]
    public async Task A_throwing_writer_keeps_the_total_for_the_next_flush()
    {
        await using var fixture = await Fixture.StartAsync();
        await fixture.Client.GetAsync("/cs2/");
        await fixture.Client.GetAsync("/cs2/");
        fixture.Writer.Throws = true;

        Assert.False(await fixture.Flusher.FlushAsync(CancellationToken.None));
        Assert.Equal(2, fixture.Store.Peek(Today));

        fixture.Writer.Throws = false;
        await fixture.Client.GetAsync("/cs2/");
        Assert.True(await fixture.Flusher.FlushAsync(CancellationToken.None));
        Assert.Equal((Today, "AllPageViews", 3L), Assert.Single(fixture.Writer.Calls));
    }

    [Fact]
    public async Task The_first_counted_request_after_the_interval_starts_a_flush()
    {
        await using var fixture = await Fixture.StartAsync();
        await fixture.Client.GetAsync("/cs2/");
        Assert.Empty(fixture.Writer.Calls);

        fixture.Time.Advance(TimeSpan.FromSeconds(60));
        await fixture.Client.GetAsync("/cs2/");

        await WaitFor(() => fixture.Writer.Calls.Count == 1);
        Assert.Equal((Today, "AllPageViews", 2L), Assert.Single(fixture.Writer.Calls));
    }

    [Fact]
    public async Task Stopping_the_application_starts_a_last_flush()
    {
        var fixture = await Fixture.StartAsync();
        await fixture.Client.GetAsync("/cs2/");

        await fixture.DisposeAsync();

        Assert.Equal((Today, "AllPageViews", 1L), Assert.Single(fixture.Writer.Calls));
    }

    [Fact]
    public void Disabled_registers_nothing()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Analytics:PageViewCounter:Enabled"] = "false",
        }).Build();
        var services = new ServiceCollection();

        new AnalyticsModule().Register(services, configuration, new TestHostEnvironment());

        Assert.Empty(services);
    }

    [Fact]
    public void Enabled_registers_the_pipeline_entry_at_order_45_once()
    {
        var services = new ServiceCollection();

        new AnalyticsModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        var descriptor = Assert.Single(services, item => item.ServiceType == typeof(ISeoMiddlewareRegistration));
        Assert.Equal(typeof(PageViewCounterMiddlewareRegistration), descriptor.ImplementationType);
        Assert.Equal(45, PageViewCounterMiddlewareRegistration.PipelineOrder);
        Assert.Single(services, item => item.ServiceType == typeof(PageViewCounterStore));
        Assert.Single(services, item => item.ServiceType == typeof(PageViewCounterFlusher));
    }

    [Fact]
    public void The_shipped_configuration_holds_the_documented_values()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.Analytics.json"))
            .Build();
        var options = new PageViewCounterOptions();
        configuration.GetSection(PageViewCounterOptions.SectionName).Bind(options);

        Assert.True(options.Enabled);
        Assert.Equal(60, options.FlushIntervalSeconds);
        Assert.Equal(["/account/", "/owner/", "/api/", "/embed/", "/health", "/style-guide/"], options.ExcludedPathPrefixes);
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(25);
        }

        Assert.True(condition());
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly IHost host;
        private readonly Dictionary<string, int> handlerCalls = [];

        private Fixture(IHost host, FakeTimeProvider time, RecordingVisitCounterWriter writer)
        {
            this.host = host;
            Time = time;
            Writer = writer;
            Client = host.GetTestClient();
        }

        public FakeTimeProvider Time { get; }

        public RecordingVisitCounterWriter Writer { get; }

        public HttpClient Client { get; }

        public PageViewCounterStore Store => host.Services.GetRequiredService<PageViewCounterStore>();

        public PageViewCounterFlusher Flusher => host.Services.GetRequiredService<PageViewCounterFlusher>();

        public int HandlerCalls(string path) => handlerCalls.GetValueOrDefault(path);

        public Task<HttpResponseMessage> Get(string path, string userAgent)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
            return Client.SendAsync(request);
        }

        public static async Task<Fixture> StartAsync(int flushIntervalSeconds = 60)
        {
            var time = new FakeTimeProvider(Start);
            var writer = new RecordingVisitCounterWriter();
            Fixture? fixture = null;
            var host = new HostBuilder()
                .ConfigureWebHost(web => web
                    .UseTestServer()
                    .ConfigureAppConfiguration(configuration => configuration
                        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.Analytics.json"))
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["Analytics:PageViewCounter:FlushIntervalSeconds"] = flushIntervalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            ["CrawlerLogs:Crawlers:Googlebot:UserAgentToken"] = "Googlebot",
                            ["CrawlerLogs:Crawlers:Bingbot:UserAgentToken"] = "Bingbot",
                        }))
                    .ConfigureServices((context, services) =>
                    {
                        services.AddSingleton<TimeProvider>(time);
                        services.AddSingleton<IVisitCounterWriter>(writer);
                        services.AddRouting();
                        services.AddOutputCache();
                        new AnalyticsModule().Register(services, context.Configuration, context.HostingEnvironment);
                        services.AddSingleton<IStartupFilter, SeoPipelineStartupFilter>();
                    })
                    .Configure(application =>
                    {
                        application.UseRouting();
                        application.UseOutputCache();
                        application.UseEndpoints(endpoints =>
                        {
                            endpoints.MapGet("/data.json", () => Results.Json(new { value = 1 }));
                            endpoints.MapGet("/cached/", (HttpContext http) =>
                            {
                                fixture!.handlerCalls["/cached/"] = fixture.handlerCalls.GetValueOrDefault("/cached/") + 1;
                                return Results.Content("<html></html>", "text/html; charset=utf-8");
                            }).CacheOutput();
                            endpoints.MapMethods("{**path}", ["GET", "POST"], (HttpContext http) =>
                                http.Request.Path.Value!.StartsWith("/missing", StringComparison.Ordinal)
                                    ? Results.NotFound()
                                    : Results.Content("<html></html>", "text/html; charset=utf-8"));
                        });
                    }))
                .Build();
            await host.StartAsync();
            fixture = new Fixture(host, time, writer);
            return fixture;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await host.StopAsync();
            host.Dispose();
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
