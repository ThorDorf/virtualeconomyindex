using System.Globalization;
using System.Net;
using System.Text;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Tests.SteamGames;

/// <summary>
/// Rust, Dota 2 and Team Fortress 2 from Waxpeer's price list to the pages (EXP-004), in the one Web host with its real modules
/// and configuration. Every answer is written by hand in the documented shape; no request leaves the test.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SteamGamesSmokeTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string CounterStrikeListings = """
        SELECT COUNT(*) FROM marketplace_listing_summaries AS summary
        JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.connector_name = 'Waxpeer'
        JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier AND variant.game_identifier = 1
        WHERE summary.quantity > 0
        """;

    /// <summary>Words of Counter-Strike 2 that no page of another game may show.</summary>
    private static readonly string[] CounterStrikeWords = ["exterior", "StatTrak", "float", "Factory New", "Counter-Strike"];

    private readonly PriceListHandler priceLists = new();

    public void Dispose() => priceLists.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        await ReadAsync("UPDATE games SET is_released = 0 WHERE slug IN ('rust', 'dota2', 'tf2'); SELECT 0");
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task ThePriceListsBecomePagesAndLeaveCounterStrikeAlone()
    {
        priceLists.Answers["rust"] = List(("Tempered AK47", "AK47u", 12340, 57), ("Blackout Hoodie", "Hoodie", 4500, 3), ("Big Grin", null, 900000, 1));
        priceLists.Answers["dota2"] = List(("Exalted Manifold Paradox", "Wearable", 31000, 4), ("Treasure of the Crimson Witness", "Treasure", 700, 90));
        priceLists.Answers["tf2"] = List(("Mann Co. Supply Crate Key", null, 1650, 4000), ("Strange " + new string('a', 120) + " Rocket Launcher", "Primary weapon", 5000, 2));
        var clock = new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc));
        using var hosting = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>
        {
            ["CatalogueImport:Waxpeer:MinimumItems"] = "2",
            ["CatalogueImport:Waxpeer:BatchSize"] = "2",
            ["Connectors:Waxpeer:RateLimit:TokenLimit"] = "1000",
        });
        using var factory = hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddHttpClient("Waxpeer").ConfigurePrimaryHttpMessageHandler(() => priceLists);
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/rust/")).StatusCode);

        var counterStrikeListings = await ReadAsync(CounterStrikeListings);
        Assert.True(counterStrikeListings > 0, "The sample data has no Counter-Strike listing at Waxpeer.");

        await RunJobAsync(factory.Services, clock, "MarketplaceConfigurationSyncJob");
        Assert.Equal("skipped: no item variants yet for game rust", await RunJobAsync(factory.Services, clock, "ConnectorPollingJob:Waxpeer:rust"));
        Assert.Equal("tf2: 2 items listed, 0 without a category, 2 added, 0 changed", await RunJobAsync(factory.Services, clock, "WaxpeerCatalogueImportJob"));
        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM items WHERE game_identifier = 30 AND category_identifier IS NULL"));
        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM items WHERE game_identifier = 30 AND JSON_UNQUOTE(JSON_EXTRACT(attributes, '$.kind')) = 'AK47u'"));
        Assert.Equal("tf2: 2 items listed, 0 without a category, 0 added, 0 changed", await RunJobAsync(factory.Services, clock, "WaxpeerCatalogueImportJob"));
        foreach (var (game, count) in new[] { ("rust", 3), ("dota2", 2), ("tf2", 2) })
        {
            Assert.Contains($"matched={count} unmatched=0", await RunJobAsync(factory.Services, clock, "ConnectorPollingJob:Waxpeer:" + game), StringComparison.Ordinal);
        }

        // A complete list of one game delists what is missing from that game, and nothing of another.
        priceLists.Answers["rust"] = List(("Tempered AK47", "AK47u", 12340, 57), ("Blackout Hoodie", "Hoodie", 4500, 3));
        await RunJobAsync(factory.Services, clock, "ConnectorPollingJob:Waxpeer:rust");
        Assert.Equal(2m, await ReadAsync(CounterStrikeListings.Replace("game_identifier = 1", "game_identifier = 30", StringComparison.Ordinal)));
        Assert.Equal(2m, await ReadAsync(CounterStrikeListings.Replace("game_identifier = 1", "game_identifier = 31", StringComparison.Ordinal)));
        Assert.Equal(counterStrikeListings, await ReadAsync(CounterStrikeListings));
        Assert.Equal(4m, await ReadAsync("SELECT COUNT(*) FROM connector_health WHERE connector_name = 'Waxpeer' OR connector_name LIKE 'Waxpeer:%'"));

        foreach (var job in new[] { "ReferencePriceJob", "HourlyRollupJob", "DailyRollupJob", "IndexStateEvaluationJob" })
        {
            await RunJobAsync(factory.Services, clock, job);
        }

        await ReadAsync("UPDATE games SET is_released = 1 WHERE slug IN ('rust', 'dota2', 'tf2'); SELECT 0");
        using var released = hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var releasedClient = released.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        foreach (var (hub, site) in new[] { ("/rust/", "rust.tm"), ("/dota2/", "market.dota2.net"), ("/tf2/", "tf2.tm") })
        {
            // Every hub names its own sources in its own text.
            Assert.Contains(site, await ReadPageAsync(releasedClient, hub), StringComparison.Ordinal);
        }

        Assert.Contains("/rust/weapons/", await ReadPageAsync(releasedClient, "/rust/"), StringComparison.Ordinal);
        Assert.Contains("/rust/items/tempered-ak47/", await ReadPageAsync(releasedClient, "/rust/weapons/"), StringComparison.Ordinal);
        var rust = await ReadPageAsync(releasedClient, "/rust/items/tempered-ak47/");
        Assert.Contains("$12.34", rust, StringComparison.Ordinal);
        Assert.Contains("Waxpeer", rust, StringComparison.Ordinal);
        Assert.Contains("steamstatic.com/economy/image/picture-key/", rust, StringComparison.Ordinal);
        Assert.Contains("$31.00", await ReadPageAsync(releasedClient, "/dota2/items/exalted-manifold-paradox/"), StringComparison.Ordinal);
        Assert.Contains("$1.65", await ReadPageAsync(releasedClient, "/tf2/items/mann-co-supply-crate-key/"), StringComparison.Ordinal);
        Assert.Contains("One key", await ReadPageAsync(releasedClient, "/tf2/"), StringComparison.Ordinal);
        Assert.Contains("3 keys", await ReadPageAsync(releasedClient, "/tf2/weapons/"), StringComparison.Ordinal);
        Assert.Contains("All Team Fortress 2 items", await ReadPageAsync(releasedClient, "/tf2/all-items/"), StringComparison.Ordinal);
    }

    private static string List(params (string Name, string? Type, int Price, int Count)[] items) =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            success = true,
            items = items.Select(item => new
            {
                name = item.Name,
                type = item.Type,
                min = item.Price,
                count = item.Count,
                img = "https://community.cloudflare.steamstatic.com/economy/image/picture-key/360fx360f",
            }),
        });

    private static async Task<string> ReadPageAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path} answered {(int)response.StatusCode}.");
        var document = new HtmlParser().ParseDocument(html);
        var text = document.Title + " " + document.QuerySelector("meta[name=description]")?.GetAttribute("content") + " " + document.QuerySelector("main")!.TextContent;
        Assert.All(CounterStrikeWords, word => Assert.DoesNotContain(word, text, StringComparison.OrdinalIgnoreCase));
        return html;
    }

    /// <summary>Runs one job step after step, as <c>--run-job</c> does, and returns its last summary.</summary>
    private static async Task<string?> RunJobAsync(IServiceProvider services, FakeTimeProvider clock, string name)
    {
        string? savedState = null;
        for (var step = 0; step < 100; step++)
        {
            await using var scope = services.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>()
                .Concat(scope.ServiceProvider.GetServices<IBackgroundJobSource>().SelectMany(source => source.CreateJobs()))
                .Single(candidate => candidate.Name == name);
            var now = clock.GetUtcNow().UtcDateTime;
            var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, savedState), CancellationToken.None);
            if (result.IsComplete)
            {
                return result.Summary;
            }

            savedState = result.SavedState;
        }

        throw new InvalidOperationException($"{name} did not complete in 100 steps.");
    }

    private async Task<decimal> ReadAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Constant statements of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return Convert.ToDecimal(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private sealed class PriceListHandler : HttpMessageHandler
    {
        public Dictionary<string, string> Answers { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(Answers[request.RequestUri!.Query.Replace("?game=", string.Empty, StringComparison.Ordinal)], Encoding.UTF8, "application/json"),
            });
    }
}
