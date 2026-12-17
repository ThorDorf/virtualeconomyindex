using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Catalogue.CounterStrike2;

/// <summary>The catalogue client wired to recorded files, a fake clock and a temporary content root.</summary>
internal sealed class CatalogueTestContext : IDisposable
{
    public const string FixtureDate = "2026-12-17";

    private const string RequestPathPrefix = "/ByMykel/CSGO-API/main/public/api/en/";

    private readonly ServiceProvider provider;

    /// <summary>
    /// <paramref name="contentRoot"/> is shared between contexts, so a later context sees the copy an earlier one wrote.
    /// <paramref name="fileOverrides"/> maps a file name to the path of a file served in place of the recorded fixture;
    /// <paramref name="statusOverrides"/> maps a file name to a status answered instead of any body.
    /// </summary>
    public CatalogueTestContext(
        string contentRoot,
        bool enabled = true,
        IReadOnlyDictionary<string, string>? fileOverrides = null,
        IReadOnlyDictionary<string, HttpStatusCode>? statusOverrides = null)
    {
        ContentRoot = contentRoot;
        string configurationFolder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.ByMykelCatalogue.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connectors:ByMykelCatalogue:Enabled"] = enabled ? "true" : "false",
                ["Connectors:ByMykelCatalogue:RateLimit:TokenLimit"] = "1000",
                ["Connectors:ByMykelCatalogue:RateLimit:TokensPerPeriod"] = "1000",
                ["Connectors:ByMykelCatalogue:RateLimit:PeriodSeconds"] = "1",
            })
            .Build();

        TimeProvider = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        Handler = new RecordedResponseHandler();
        foreach (string fileName in ByMykelCatalogueFilesForTests.All)
        {
            if (statusOverrides is not null && statusOverrides.TryGetValue(fileName, out HttpStatusCode status))
            {
                Handler.MapStatus(HttpMethod.Get, RequestPathPrefix + fileName, status, status == HttpStatusCode.TooManyRequests ? TimeSpan.FromSeconds(60) : null);
                continue;
            }

            string path = fileOverrides is not null && fileOverrides.TryGetValue(fileName, out string? overridePath)
                ? overridePath
                : FixturePathFor(fileName);
            Handler.Map(HttpMethod.Get, RequestPathPrefix + fileName, path);
        }

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(TimeProvider);
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment(contentRoot));
        services.AddByMykelCatalogue(configuration);
        RecordedResponseHandler handler = Handler;
        services.AddHttpClient(ByMykelCatalogueClient.ConnectorName).ConfigurePrimaryHttpMessageHandler(() => handler);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        Source = provider.GetRequiredService<ICounterStrike2CatalogueSource>();
    }

    public string ContentRoot { get; }

    public FakeTimeProvider TimeProvider { get; }

    public RecordedResponseHandler Handler { get; }

    public ICounterStrike2CatalogueSource Source { get; }

    /// <summary>The folder of the last good copy as the fragment names it.</summary>
    public string CopyDirectory => Path.Combine(ContentRoot, "App_Data", "catalogue-data", "cs2");

    public static string FixturePathFor(string fileName) =>
        Path.Combine(
            AppContext.BaseDirectory,
            "Catalogue",
            "CounterStrike2",
            "Fixtures",
            $"{Path.GetFileNameWithoutExtension(fileName)}-{FixtureDate}.json");

    public static string CreateContentRoot()
    {
        string path = Path.Combine(Path.GetTempPath(), "catalogue-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>Writes a changed copy of a fixture (every record the filter keeps, then the edit) and returns its path.</summary>
    public static string WriteChangedFixture(string contentRoot, string fileName, Func<JsonArray, JsonArray> change)
    {
        JsonArray records = JsonNode.Parse(File.ReadAllText(FixturePathFor(fileName)))!.AsArray();
        string path = Path.Combine(contentRoot, "changed-" + fileName);
        File.WriteAllText(path, change(records).ToJsonString(), new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return path;
    }

    public static string WriteText(string contentRoot, string fileName, string text)
    {
        string path = Path.Combine(contentRoot, "text-" + fileName);
        File.WriteAllText(path, text);
        return path;
    }

    public void Dispose() => provider.Dispose();
}

/// <summary>The file names the client downloads, spelled out here so a change to the client's list fails a test.</summary>
internal static class ByMykelCatalogueFilesForTests
{
    public static readonly IReadOnlyList<string> All =
    [
        "agents.json",
        "collections.json",
        "crates.json",
        "graffiti.json",
        "keychains.json",
        "keys.json",
        "music_kits.json",
        "patches.json",
        "skins.json",
        "skins_not_grouped.json",
        "stickers.json",
    ];
}

internal sealed class TestHostEnvironment(string contentRoot) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = Environments.Development;

    public string ApplicationName { get; set; } = "Tests";

    public string ContentRootPath { get; set; } = contentRoot;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
