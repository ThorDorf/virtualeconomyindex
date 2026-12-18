using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.GameUpdates;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.GameUpdates;

public sealed class SteamNewsFeedClientTests
{
    private const string RequestPathPrefix = "/ISteamNews/GetNewsForApp/v2/";

    [Fact]
    public async Task ReturnsOnlyOfficialPostsNewestFirst()
    {
        using SteamNewsFeedTestContext context = new();
        context.Handler.Map(HttpMethod.Get, RequestPathPrefix, FixturePath("getnewsforapp-documentation-example.json"));

        IReadOnlyList<GameNewsPost> posts = await context.Source.GetLatestAsync("cs2", CancellationToken.None);

        string[] expectedSourceKeys = ["1000000000000000001", "1000000000000000002"];
        Assert.Equal(expectedSourceKeys, posts.Select(post => post.SourceKey).ToArray());
        Assert.All(posts, post => Assert.Equal("steam_community_announcements", post.FeedName));
        Assert.Equal("https://store.steampowered.com/news/app/730/view/1000000000000000001", posts[0].Url);
    }

    [Fact]
    public async Task MalformedItemsDoNotReachTheCaller()
    {
        using SteamNewsFeedTestContext context = new();
        context.Handler.Map(HttpMethod.Get, RequestPathPrefix, FixturePath("getnewsforapp-documentation-example.json"));

        IReadOnlyList<GameNewsPost> posts = await context.Source.GetLatestAsync("cs2", CancellationToken.None);

        Assert.DoesNotContain(posts, post => post.SourceKey is "1000000000000000003" or "1000000000000000004" or "1000000000000000005");
    }

    [Fact]
    public async Task EmptyResponseReturnsNoPosts()
    {
        using SteamNewsFeedTestContext context = new();
        context.Handler.Map(HttpMethod.Get, RequestPathPrefix, FixturePath("getnewsforapp-empty-documentation-example.json"));

        IReadOnlyList<GameNewsPost> posts = await context.Source.GetLatestAsync("cs2", CancellationToken.None);

        Assert.Empty(posts);
    }

    [Fact]
    public async Task TooManyRequestsSendsExactlyOneRequestAndPauses()
    {
        using SteamNewsFeedTestContext context = new();
        context.Handler.MapStatus(HttpMethod.Get, RequestPathPrefix, HttpStatusCode.TooManyRequests, TimeSpan.FromSeconds(60));

        await Assert.ThrowsAsync<ConnectorPausedException>(() => context.Source.GetLatestAsync("cs2", CancellationToken.None));

        Assert.Single(context.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task DisabledConnectorSendsNothing()
    {
        using SteamNewsFeedTestContext context = new(enabled: false);
        context.Handler.Map(HttpMethod.Get, RequestPathPrefix, FixturePath("getnewsforapp-documentation-example.json"));

        IReadOnlyList<GameNewsPost> posts = await context.Source.GetLatestAsync("cs2", CancellationToken.None);

        Assert.Empty(posts);
        Assert.Empty(context.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task GameWithoutConfiguredSourceSendsNothing()
    {
        using SteamNewsFeedTestContext context = new();
        context.Handler.Map(HttpMethod.Get, RequestPathPrefix, FixturePath("getnewsforapp-documentation-example.json"));

        IReadOnlyList<GameNewsPost> posts = await context.Source.GetLatestAsync("dota2", CancellationToken.None);

        Assert.Empty(posts);
        Assert.Empty(context.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task NoRequestCarriesAKeyACookieOrAnAuthorizationHeader()
    {
        using SteamNewsFeedTestContext context = new();
        context.Handler.Map(HttpMethod.Get, RequestPathPrefix, FixturePath("getnewsforapp-documentation-example.json"));

        await context.Source.GetLatestAsync("cs2", CancellationToken.None);

        HttpRequestMessage request = Assert.Single(context.Handler.ReceivedRequests);
        Assert.Equal(RequestPathPrefix, request.RequestUri!.AbsolutePath);
        Assert.DoesNotContain("key=", request.RequestUri.Query, StringComparison.OrdinalIgnoreCase);
        Assert.False(request.Headers.Contains("Cookie"));
        Assert.Null(request.Headers.Authorization);
    }

    [Fact]
    public void FragmentIsDisabledAndHasEveryKey()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.SteamNewsFeed.json"), optional: false)
            .Build();

        Assert.False(bool.Parse(configuration["Connectors:SteamNewsFeed:Enabled"]!));
        string[] keys =
        [
            "Connectors:SteamNewsFeed:DisplayEnabled",
            "Connectors:SteamNewsFeed:BaseAddress",
            "Connectors:SteamNewsFeed:PollingIntervalSeconds",
            "Connectors:SteamNewsFeed:RateLimit:TokenLimit",
            "Connectors:SteamNewsFeed:RateLimit:TokensPerPeriod",
            "Connectors:SteamNewsFeed:RateLimit:PeriodSeconds",
            "Connectors:SteamNewsFeed:AttributionText",
            "Connectors:SteamNewsFeed:TermsUrl",
            "Connectors:SteamNewsFeed:TermsReviewedOnDate",
            "GameUpdates:Sources:cs2:NewsFeedUrl",
            "GameUpdates:Sources:cs2:OfficialFeedNames:0",
        ];
        foreach (string key in keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(configuration[key]), key);
        }
    }

    private static string FixturePath(string fileName) => Path.Combine(AppContext.BaseDirectory, "GameUpdates", "Fixtures", fileName);

    /// <summary>The Steam news client wired to recorded responses, a fake clock and generous rate limits.</summary>
    private sealed class SteamNewsFeedTestContext : IDisposable
    {
        private readonly ServiceProvider provider;

        public SteamNewsFeedTestContext(bool enabled = true)
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Shared.json"), optional: false)
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.SteamNewsFeed.json"), optional: false)
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Connectors:SteamNewsFeed:Enabled"] = enabled ? "true" : "false",
                    ["Connectors:SteamNewsFeed:RateLimit:TokenLimit"] = "1000",
                    ["Connectors:SteamNewsFeed:RateLimit:TokensPerPeriod"] = "1000",
                    ["Connectors:SteamNewsFeed:RateLimit:PeriodSeconds"] = "1",
                })
                .Build();

            Handler = new RecordedResponseHandler();
            RecordedResponseHandler handler = Handler;
            ServiceCollection services = new();
            services.AddLogging();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero)));
            services.AddSteamNewsFeed(configuration);
            services.AddHttpClient(SteamNewsFeedClient.ConnectorName).ConfigurePrimaryHttpMessageHandler(() => handler);
            provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            Source = provider.GetRequiredService<IGameNewsFeedSource>();
        }

        public RecordedResponseHandler Handler { get; }

        public IGameNewsFeedSource Source { get; }

        public void Dispose() => provider.Dispose();
    }
}
