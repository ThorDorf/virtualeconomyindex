using System.Globalization;
using System.IO.Compression;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Scryfall;

/// <summary>
/// The Scryfall connector wired to the shipped fragments, a temporary connector folder, recorded responses for the
/// listing, an in-memory download host with <c>Range</c> support, forward-only file streams and a
/// <see cref="FakeTimeProvider"/> that advances one second at every reading of the clock, so a step covers only a few
/// blocks or lines.
/// </summary>
internal sealed class ScryfallTestContext : IDisposable
{
    public const string ConnectorName = "Scryfall";
    public const string FirstUpdatedAt = "2026-12-20T09:09:45.117+00:00";
    public const string FirstStamp = "20261220090945";
    public const string FirstDownloadPath = "/default-cards/default-cards-20261220090945.jsonl.gz";
    public const string ListingPath = "/bulk-data";
    public const int StepSeconds = 6;

    private static readonly DateTimeOffset StartTime = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly ServiceProvider provider;

    private ScryfallTestContext(IDictionary<string, string?> overrides)
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(ListingDirectory);

        string configurationFolder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Scryfall.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connectors:Scryfall:Enabled"] = "true",
                ["Connectors:Scryfall:RateLimit:TokenLimit"] = "1000",
                ["Connectors:Scryfall:RateLimit:TokensPerPeriod"] = "1000",
                ["Connectors:Scryfall:RateLimit:PeriodSeconds"] = "1",
                ["Connectors:Scryfall:DownloadChunkKilobytes"] = "8",
                ["Connectors:Scryfall:StepSafetySeconds"] = "1",
            })
            .AddInMemoryCollection(overrides)
            .Build();

        TimeProvider = new FakeTimeProvider(StartTime) { AutoAdvanceAmount = TimeSpan.FromSeconds(1) };
        RecordedResponses = new RecordedResponseHandler();
        Server = new ScryfallDownloadServer(RecordedResponses);
        FileOpener = new ForwardOnlyFileOpener();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(TimeProvider);
        services.AddSingleton<IConnectorDataDirectory>(new FixedConnectorDataDirectory(RootDirectory));
        services.AddSingleton<IScryfallFileOpener>(FileOpener);
        services.AddScryfallConnector(configuration);
        services.AddHttpClient(ConnectorName).ConfigurePrimaryHttpMessageHandler(() => Server);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        Connector = provider.GetRequiredService<ScryfallConnector>();
    }

    /// <summary>The fixture extract as committed (decompressed).</summary>
    public static byte[] ExtractBytes { get; } = File.ReadAllBytes(FixturePath.For(ConnectorName, "default-cards-extract.jsonl"));

    public string RootDirectory { get; } = Path.Combine(Path.GetTempPath(), "scryfall-connector-tests-" + Guid.NewGuid().ToString("N"));

    public string ConnectorDirectory => Path.Combine(RootDirectory, ConnectorName);

    public ScryfallConnector Connector { get; }

    public FakeTimeProvider TimeProvider { get; }

    public RecordedResponseHandler RecordedResponses { get; }

    public ScryfallDownloadServer Server { get; }

    public ForwardOnlyFileOpener FileOpener { get; }

    private string ListingDirectory => Path.Combine(RootDirectory, "listing");

    /// <summary>A context serving the gzip of the fixture extract under the listed address.</summary>
    public static ScryfallTestContext Create(IDictionary<string, string?>? overrides = null)
    {
        ScryfallTestContext context = new(overrides ?? new Dictionary<string, string?>());
        context.Publish(FirstUpdatedAt, FirstDownloadPath, Compress(ExtractBytes));
        return context;
    }

    /// <summary>Compresses bytes into one gzip member in memory, as the tests serve them.</summary>
    public static byte[] Compress(byte[] content)
    {
        using MemoryStream output = new();
        using (GZipStream gzip = new(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(content);
        }

        return output.ToArray();
    }

    /// <summary>
    /// Makes the listing name a file with this <c>updated_at</c> and address, with the <c>compressed_size</c> of
    /// <paramref name="compressed"/>, and serves those bytes at the address.
    /// </summary>
    public void Publish(string updatedAt, string downloadPath, byte[] compressed, long? listedCompressedSize = null)
    {
        JsonNode listing = JsonNode.Parse(File.ReadAllText(FixturePath.For(ConnectorName, "bulk-data.json")))!;
        JsonNode entry = listing["data"]!.AsArray().Single(node => (string?)node!["type"] == "default_cards")!;
        entry["updated_at"] = updatedAt;
        entry["jsonl_download_uri"] = "https://" + ScryfallDownloadServer.DownloadHost + downloadPath;
        entry["compressed_size"] = listedCompressedSize ?? compressed.LongLength;

        string listingPath = Path.Combine(ListingDirectory, "bulk-data-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(listingPath, listing.ToJsonString());
        RecordedResponses.Map(HttpMethod.Get, ListingPath, listingPath);
        Server.Serve(downloadPath, compressed);
    }

    public ConnectorFetchContext FetchContext(string? resumeCursor) => new(
        GameSlug: "cs2",
        SourceGameKey: "730",
        PollStartedAtUtc: TimeProvider.GetUtcNow().UtcDateTime,
        RequestedMarketHashNames: [],
        ResumeCursor: resumeCursor);

    /// <summary>One preparation step with a deadline <see cref="StepSeconds"/> seconds from now.</summary>
    public Task<SnapshotPreparation> PrepareAsync(string? resumeCursor)
    {
        DateTime deadlineUtc = TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(StepSeconds);
        return Connector.PrepareSnapshotAsync(FetchContext(resumeCursor), deadlineUtc, CancellationToken.None);
    }

    /// <summary>Steps from <paramref name="resumeCursor"/> until <c>Ready</c>; every answer, in order.</summary>
    public async Task<List<SnapshotPreparation>> PrepareUntilReadyAsync(string? resumeCursor = null, int maximumSteps = 1000)
    {
        List<SnapshotPreparation> results = [];
        string? cursor = resumeCursor;
        for (int step = 0; step < maximumSteps; step++)
        {
            SnapshotPreparation result = await PrepareAsync(cursor);
            results.Add(result);
            cursor = result.ResumeCursor;
            if (result.Status == SnapshotPreparationStatus.Ready)
            {
                return results;
            }
        }

        throw new InvalidOperationException($"The preparation was not ready after {maximumSteps} steps.");
    }

    public async Task<List<MarketplaceObservation>> FetchAllAsync(string? resumeCursor)
    {
        List<MarketplaceObservation> observations = [];
        await foreach (MarketplaceObservation observation in Connector.FetchAsync(FetchContext(resumeCursor), CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }

    /// <summary>Every file of the connector folder with its bytes, by file name.</summary>
    public SortedDictionary<string, byte[]> FolderContents()
    {
        SortedDictionary<string, byte[]> contents = new(StringComparer.Ordinal);
        if (Directory.Exists(ConnectorDirectory))
        {
            foreach (string path in Directory.EnumerateFiles(ConnectorDirectory))
            {
                contents[Path.GetFileName(path)] = File.ReadAllBytes(path);
            }
        }

        return contents;
    }

    public string PathOf(string fileName) => Path.Combine(ConnectorDirectory, fileName);

    public static ScryfallPreparationCursor CursorOf(SnapshotPreparation preparation) =>
        ScryfallPreparationCursor.TryParse(preparation.ResumeCursor) ?? throw new InvalidOperationException("The preparation returned no readable cursor.");

    public static string FormatBytes(long value) => value.ToString(CultureInfo.InvariantCulture);

    public void Dispose()
    {
        provider.Dispose();
        if (Directory.Exists(RootDirectory))
        {
            Directory.Delete(RootDirectory, recursive: true);
        }
    }

    private sealed class FixedConnectorDataDirectory(string root) : IConnectorDataDirectory
    {
        public string GetDirectory(string connectorName)
        {
            string directory = Path.Combine(root, connectorName);
            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
