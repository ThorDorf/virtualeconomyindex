using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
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

namespace VirtualEconomyIndex.Web.Tests.PokemonCards;

/// <summary>
/// Pokémon cards from the source's answers to the pages (EXP-038, EXP-039), in the one Web host with its real modules and
/// configuration: the jobs read the prices, choose the cards, import a day of history and release the game by themselves. The
/// answers are the hand-written fixtures of the connector, with invented prices; no request leaves the test.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PokemonCardsSmokeTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string PollingJob = "ConnectorPollingJob:TcgCsv";

    private const string UmbreonPath = "/pokemon/items/umbreon-vmax-alternate-art-secret-215-203-evolving-skies/";

    /// <summary>Words of Counter-Strike 2 that no page of a card game may show.</summary>
    private static readonly string[] CounterStrikeWords = ["exterior", "StatTrak", "float", "skin", "Factory New", "weapon"];

    private readonly string dataDirectory = Path.Combine(Path.GetTempPath(), "pokemon-cards-" + Guid.NewGuid().ToString("N"));

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug = 'pokemon'");
        await fixture.ResetAsync();
        if (Directory.Exists(dataDirectory))
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task TheAnswersOfTheSourceBecomeSetAndCardPagesWithHistory()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc));
        using var hosting = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>
        {
            ["Storage:ConnectorDataDirectory"] = dataDirectory,
            ["Connectors:TcgCsv:Enabled"] = "true",
            ["Connectors:TcgCsv:DisplayEnabled"] = "true",
            ["HistoryImport:PokemonCards:MinimumCards"] = "5",
            ["HistoryImport:PokemonCards:MaximumDays"] = "2",
            ["HistoryImport:PokemonCards:SecondsBetweenDays"] = "0",
            ["GameRelease:Games:pokemon:MinimumPricedItems"] = "5",
        });
        using var source = new FixtureHandler();
        using var factory = hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddHttpClient("TcgCsv").ConfigurePrimaryHttpMessageHandler(() => source);
            services.AddHttpClient("TcgCsvArchive").ConfigurePrimaryHttpMessageHandler(() => source);
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/pokemon/")).StatusCode);

        // The order in which production runs them by itself.
        await RunJobAsync(factory.Services, clock, "MarketplaceConfigurationSyncJob");
        Assert.Equal("The first price list is not read yet.", await RunJobAsync(factory.Services, clock, "PokemonCardsCatalogueImportJob"));
        await RunJobAsync(factory.Services, clock, PollingJob);
        Assert.Contains("11 added", await RunJobAsync(factory.Services, clock, "PokemonCardsCatalogueImportJob"), StringComparison.Ordinal);
        Assert.Contains("0 added, 0 changed", await RunJobAsync(factory.Services, clock, "PokemonCardsCatalogueImportJob"), StringComparison.Ordinal);
        Assert.Contains("matched=12", await RunJobAsync(factory.Services, clock, PollingJob), StringComparison.Ordinal);

        // A finish without a price on the first day gets its variant when the price comes.
        source.IsSecondBuild = true;
        await RunJobAsync(factory.Services, clock, PollingJob);
        Assert.Contains("0 added, 0 changed", await RunJobAsync(factory.Services, clock, "PokemonCardsCatalogueImportJob"), StringComparison.Ordinal);
        Assert.Contains("matched=13", await RunJobAsync(factory.Services, clock, PollingJob), StringComparison.Ordinal);

        // The history waits for a card import that ran to its end, as the job runner records it.
        Assert.StartsWith("The history waits", await RunJobAsync(factory.Services, clock, "PokemonCardsHistoryImportJob"), StringComparison.Ordinal);
        await ExecuteAsync("INSERT INTO job_state (job_name, has_pending_work, consecutive_failure_count, last_completed_at_utc, created_at_utc, updated_at_utc) VALUES ('PokemonCardsCatalogueImportJob', 0, 0, '2027-01-01', '2027-01-01', '2027-01-01')");

        // A closed archive is asked once and then left alone for a day.
        source.IsArchiveClosed = true;
        Assert.StartsWith("The source refuses its archive", await RunJobAsync(factory.Services, clock, "PokemonCardsHistoryImportJob"), StringComparison.Ordinal);
        source.IsArchiveClosed = false;
        Assert.StartsWith("The source refuses its archive", await RunJobAsync(factory.Services, clock, "PokemonCardsHistoryImportJob"), StringComparison.Ordinal);
        await ExecuteAsync("DELETE FROM job_state WHERE job_name = 'PokemonCardsHistoryImportProgress'");

        // The day before yesterday has no file at the source, which is no error, and no day is asked for twice.
        Assert.Equal("2 days read from 2026-12-30 on, 11 prices stored, 0 days left.", await RunJobAsync(factory.Services, clock, "PokemonCardsHistoryImportJob"));
        Assert.Equal("Every day is imported.", await RunJobAsync(factory.Services, clock, "PokemonCardsHistoryImportJob"));
        foreach (var job in new[] { "ReferencePriceJob", "HourlyRollupJob", "DailyRollupJob", "HistoryBackcastJob", "IndexStateEvaluationJob", "GameReleaseJob" })
        {
            await RunJobAsync(factory.Services, clock, job);
        }

        // A host started after the release has nothing of the time before in its cache.
        using var released = hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var releasedClient = released.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var hub = await ReadPageAsync(releasedClient, "/pokemon/");
        Assert.InRange(hub.IndexOf("/pokemon/evolving-skies/", StringComparison.Ordinal), 0, hub.IndexOf("/pokemon/base-set/", StringComparison.Ordinal));
        Assert.DoesNotContain("/pokemon/cases/", hub, StringComparison.Ordinal);

        var set = await ReadPageAsync(releasedClient, "/pokemon/evolving-skies/");
        Assert.Contains(UmbreonPath, set, StringComparison.Ordinal);

        var card = await ReadPageAsync(releasedClient, UmbreonPath);
        Assert.Contains("$1,200.00", card, StringComparison.Ordinal);
        Assert.Contains("TCGplayer", card, StringComparison.Ordinal);
        Assert.Contains("Number: 215/203", card, StringComparison.Ordinal);
        Assert.Contains("not endorsed or certified by TCGplayer", card, StringComparison.Ordinal);
        Assert.DoesNotContain("item-marketplaces-heading", card, StringComparison.Ordinal);
        Assert.DoesNotContain("Low confidence", card, StringComparison.Ordinal);

        // A card with two finishes offers both.
        var alakazam = await ReadPageAsync(releasedClient, "/pokemon/items/alakazam-001-102-base-set/");
        Assert.Contains("Unlimited Holofoil", alakazam, StringComparison.Ordinal);
        Assert.Contains("1st Edition Holofoil", alakazam, StringComparison.Ordinal);

        using var surprise = await releasedClient.GetAsync("/pokemon/surprise-me/");
        Assert.StartsWith("/pokemon/items/", surprise.Headers.Location!.ToString(), StringComparison.Ordinal);
    }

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

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Constant statements of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Answers with the fixtures of the connector's own tests, and with "not found" for a day of the archive that has none.</summary>
    private sealed class FixtureHandler : HttpMessageHandler
    {
        private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
        {
            ["/tcgplayer/3/groups"] = "groups-constructed.json",
            ["/tcgplayer/3/604/products"] = "products-base-set-constructed.json",
            ["/tcgplayer/3/604/prices"] = "prices-base-set-constructed.json",
            ["/tcgplayer/3/2848/products"] = "products-evolving-skies-constructed.json",
            ["/tcgplayer/3/2848/prices"] = "prices-evolving-skies-constructed.json",
            ["/archive/tcgplayer/prices-2026-12-31.ppmd.7z"] = "prices-2026-12-31-constructed.ppmd.7z",
        };

        public bool IsSecondBuild { get; set; }

        public bool IsArchiveClosed { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("tcgcsv.com", request.RequestUri!.Host);
            var path = request.RequestUri.AbsolutePath;
            if (IsArchiveClosed && path.StartsWith("/archive/", StringComparison.Ordinal))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden));
            }

            byte[]? body = path == "/last-updated.txt"
                ? Encoding.UTF8.GetBytes(IsSecondBuild ? "2027-01-01T10:05:00+0000" : "2026-12-31T20:05:00+0000")
                : Files.TryGetValue(path, out var file) ? File.ReadAllBytes(Path.Combine(FixtureFolder(), file)) : null;
            if (IsSecondBuild && body is not null && path == "/tcgplayer/3/604/prices")
            {
                body = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(body).Replace("\"marketPrice\": null", "\"marketPrice\": 800.0", StringComparison.Ordinal));
            }

            Assert.True(body is not null || path.StartsWith("/archive/", StringComparison.Ordinal), string.Create(CultureInfo.InvariantCulture, $"Unexpected request {path}"));
            return Task.FromResult(body is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });
        }

        private static string FixtureFolder([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(
            Path.GetDirectoryName(path)!, "..", "..", "VirtualEconomyIndex.Ingestion.Tests", "Connectors", "TcgCsv", "Fixtures"));
    }
}
