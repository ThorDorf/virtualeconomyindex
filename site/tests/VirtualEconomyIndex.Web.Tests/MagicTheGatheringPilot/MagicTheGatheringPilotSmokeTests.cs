using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Tests.MagicTheGatheringPilot;

/// <summary>
/// The Magic pilot from the prepared Scryfall file to the pages (task EXP-044 step 5), in the one Web host with its real modules
/// and configuration: the jobs create the marketplace, choose and import the cards, write their prices, and then the released game
/// shows a hub, a category page and a card page. The bulk file is the 200-card extract of EXP-042; no request leaves the test.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MagicTheGatheringPilotSmokeTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string Stamp = "20270101090000";

    private const string PollingJob = "ConnectorPollingJob:Scryfall";

    private const string ImportJob = "MagicTheGatheringCatalogueImportJob";

    private const string HistoryJob = "TradingCardsHistoryImportJob";

    /// <summary>Words of Counter-Strike 2 that no page of a card game may show.</summary>
    private static readonly string[] CounterStrikeWords = ["exterior", "StatTrak", "float", "skin", "Factory New", "weapon"];

    private readonly string dataDirectory = Path.Combine(Path.GetTempPath(), "magic-pilot-" + Guid.NewGuid().ToString("N"));

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug = 'mtg'");
        await fixture.ResetAsync();
        if (Directory.Exists(dataDirectory))
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task ThePreparedFileBecomesCardPagesWithPrices()
    {
        WritePreparedBulkFile();
        var clock = new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc));
        using var hosting = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>
        {
            ["Storage:ConnectorDataDirectory"] = dataDirectory,
            ["Connectors:Scryfall:Enabled"] = "true",
            ["Connectors:Scryfall:DisplayEnabled"] = "true",
            ["CatalogueImport:MagicTheGathering:MinimumCards"] = "40",
            ["IndexationGate:SingleSourceGames:mtg:RequiresImage"] = "false",
            ["HistoryImport:TradingCards:Games:mtg:MinimumCards"] = "40",
            ["HistoryImport:TradingCards:MaximumDays"] = "2",
            ["HistoryImport:TradingCards:SecondsBetweenDays"] = "0",
        });
        using var factory = hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddHttpClient("Scryfall").ConfigurePrimaryHttpMessageHandler(() => new ListingHandler());
            services.AddSingleton<ITcgCsvArchiveClient, ArchiveWithOneCard>();
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/mtg/")).StatusCode);

        // The order in which production runs them by itself: the poll prepares the file, the import reads it, the next poll writes prices.
        await RunJobAsync(factory.Services, clock, "MarketplaceConfigurationSyncJob");
        Assert.Equal("skipped: no item variants yet for game mtg", await RunJobAsync(factory.Services, clock, PollingJob));
        Assert.Contains("items: 49 added", await RunJobAsync(factory.Services, clock, ImportJob), StringComparison.Ordinal);
        Assert.Contains("matched=49", await RunJobAsync(factory.Services, clock, PollingJob), StringComparison.Ordinal);

        // Past prices come by the TCGplayer product of the printing, and only for the finish without foil.
        await ExecuteAsync("INSERT INTO job_state (job_name, has_pending_work, consecutive_failure_count, last_completed_at_utc, created_at_utc, updated_at_utc) VALUES ('MagicTheGatheringCatalogueImportJob', 0, 0, '2027-01-01', '2027-01-01', '2027-01-01')");
        Assert.Contains("2 days read", await RunJobAsync(factory.Services, clock, HistoryJob), StringComparison.Ordinal);
        Assert.Equal([12.50m, 12.50m], await ReadImportedPricesAsync("birds-of-paradise"));
        foreach (var job in new[] { "ReferencePriceJob", "HourlyRollupJob", "DailyRollupJob", "IndexStateEvaluationJob" })
        {
            await RunJobAsync(factory.Services, clock, job);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/mtg/items/birds-of-paradise/")).StatusCode);
        await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'mtg'");
        using var released = hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var releasedClient = released.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var hub = await ReadPageAsync(releasedClient, "/mtg/");
        Assert.Contains("/mtg/creatures/", hub, StringComparison.Ordinal);
        Assert.DoesNotContain("/mtg/cases/", hub, StringComparison.Ordinal);

        var category = await ReadPageAsync(releasedClient, "/mtg/creatures/");
        Assert.Contains("noindex", category, StringComparison.Ordinal);
        Assert.Contains("/mtg/items/birds-of-paradise/", category, StringComparison.Ordinal);

        var card = await ReadPageAsync(releasedClient, "/mtg/items/birds-of-paradise/");
        Assert.Contains("noindex", card, StringComparison.Ordinal);
        Assert.Contains("$13.83", card, StringComparison.Ordinal);
        Assert.Contains("Scryfall", card, StringComparison.Ordinal);
        Assert.Contains("<time", card, StringComparison.Ordinal);
        Assert.Contains("id=\"chart\"", card, StringComparison.Ordinal);
        Assert.DoesNotContain("item-marketplaces-heading", card, StringComparison.Ordinal);
        Assert.Contains("Dominaria United, collector number", card, StringComparison.Ordinal);
        Assert.Contains("Mana cost: 1G<", card, StringComparison.Ordinal);
        Assert.Contains("data-item-tint=\"9\"", card, StringComparison.Ordinal);
        Assert.DoesNotContain("Low confidence", card, StringComparison.Ordinal);
        Assert.DoesNotContain("How easily it sells", card, StringComparison.Ordinal);

        using var surprise = await releasedClient.GetAsync("/mtg/surprise-me/");
        Assert.StartsWith("/mtg/items/", surprise.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.All([hub, card], page => Assert.Contains("unofficial Fan Content permitted under the Fan Content Policy", page, StringComparison.Ordinal));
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

    /// <summary>The two files the connector leaves after a preparation: the download and the staged price lines.</summary>
    private void WritePreparedBulkFile()
    {
        var folder = Path.Combine(dataDirectory, "Scryfall");
        Directory.CreateDirectory(folder);
        var lines = File.ReadAllLines(ExtractPath());
        using (var gzip = new GZipStream(File.Create(Path.Combine(folder, $"default-cards-{Stamp}.jsonl.gz")), CompressionLevel.Fastest))
        {
            gzip.Write(Encoding.UTF8.GetBytes(string.Join('\n', lines)));
        }

        var staged = lines
            .Select(line => Ingestion.Connectors.Scryfall.ScryfallCardSelection.ToStagedLine(
                System.Text.Json.JsonSerializer.Deserialize<Ingestion.Connectors.Scryfall.ScryfallCardLine>(line)!))
            .OfType<Ingestion.Connectors.Scryfall.ScryfallStagedLine>()
            .Select(line => System.Text.Json.JsonSerializer.Serialize(line));
        File.WriteAllLines(Path.Combine(folder, $"staged-{Stamp}.jsonl"), staged);
    }

    private static string ExtractPath([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(
        Path.GetDirectoryName(path)!, "..", "..", "VirtualEconomyIndex.Ingestion.Tests", "Connectors", "Scryfall", "Fixtures", "default-cards-extract.jsonl"));

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Constant statements of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<List<decimal>> ReadImportedPricesAsync(string slug)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT price.price_amount FROM source_price_daily AS price JOIN items AS item ON item.default_variant_identifier = price.variant_identifier WHERE item.slug = @slug",
            connection);
        command.Parameters.AddWithValue("@slug", slug);
        List<decimal> prices = [];
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            prices.Add(reader.GetDecimal(0));
        }

        return prices;
    }

    /// <summary>An archive with one card of Magic, "Birds of Paradise" from Dominaria United, in two finishes.</summary>
    private sealed class ArchiveWithOneCard : ITcgCsvArchiveClient
    {
        public Task<ILookup<int, TcgCsvPrice>?> GetPricesAsync(DateOnly day, IReadOnlyCollection<int> categories, CancellationToken cancellationToken)
        {
            Assert.Equal([1], categories);
            TcgCsvPrice[] prices = [new(200058, "Normal", 12.50m), new(200058, "Foil", 40m)];
            return Task.FromResult<ILookup<int, TcgCsvPrice>?>(prices.ToLookup(_ => 1));
        }
    }

    /// <summary>Answers the bulk-data listing with the file that is already prepared, and refuses every other request.</summary>
    private sealed class ListingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("https://api.scryfall.com/bulk-data", request.RequestUri!.ToString());
            var updatedAt = DateTime.ParseExact(Stamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    $$"""{"data":[{"type":"default_cards","updated_at":"{{updatedAt}}+00:00","jsonl_download_uri":"https://data.scryfall.io/default-cards.jsonl.gz","compressed_size":1000}]}""",
                    Encoding.UTF8,
                    "application/json"),
            });
        }
    }
}
