using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;
using VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.SteamGameCatalogue;

public sealed class SteamGameCatalogueSourceTests : IDisposable
{
    private const string ImageBaseAddress = "https://community.akamai.steamstatic.com/economy/image/";

    private readonly string temporaryFolder = Directory.CreateTempSubdirectory("steam-catalogue-").FullName;
    private readonly RecordedResponseHandler handler = new();
    private readonly List<ServiceProvider> providers = [];

    public void Dispose()
    {
        foreach (ServiceProvider provider in providers)
        {
            provider.Dispose();
        }

        handler.Dispose();
        Directory.Delete(temporaryFolder, recursive: true);
    }

    [Theory]
    [InlineData("rust", "Rust", "252490", 5)]
    [InlineData("dota2", "Dota2", "570", 6)]
    [InlineData("tf2", "TeamFortress2", "440", 4)]
    public async Task EachFixtureGivesItsItemsWithStableSourceKeys(string gameSlug, string fixtureFolder, string applicationIdentifier, int expectedCount)
    {
        handler.Map(HttpMethod.Get, PagePath(applicationIdentifier, 0), Fixture(fixtureFolder));
        ISteamGameCatalogueSource source = CreateSource(gameSlug);

        SteamGameCataloguePage first = (await source.ReadPageAsync(gameSlug, 0, CancellationToken.None))!;
        SteamGameCataloguePage second = (await source.ReadPageAsync(gameSlug, 0, CancellationToken.None))!;

        Assert.Equal(expectedCount, first.Items.Count);
        Assert.Equal(0, first.SkippedRowCount);
        Assert.Equal(expectedCount, first.NextOffset);
        Assert.Equal(first.Items, second.Items);
        Assert.All(first.Items, item =>
        {
            Assert.Equal(item.MarketHashName, item.SourceKey);
            Assert.NotNull(item.ItemType);
            Assert.StartsWith(ImageBaseAddress + "example-icon-", item.ImageSourceUrl, StringComparison.Ordinal);
            Assert.Matches("^#[0-9A-F]{6}$", item.NameColourHex);
        });
    }

    [Fact]
    public async Task TheLastPageEndsThePass()
    {
        handler.Map(HttpMethod.Get, PagePath("252490", 25), Fixture("Rust"));

        SteamGameCataloguePage page = (await CreateSource("rust").ReadPageAsync("rust", 25, CancellationToken.None))!;

        Assert.Equal(30, page.TotalCount);
        Assert.Null(page.NextOffset);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndStillMoveTheOffset()
    {
        string longName = new('a', 120);
        handler.Map(HttpMethod.Get, PagePath("440", 0), WriteTemporary($$$"""
            {"success":true,"total_count":9,"results":[
              {"hash_name":"No Description"},
              {"hash_name":"No Description"},
              {"hash_name":""},
              {"name":"No Hash Name"},
              "text",
              {"hash_name":"Odd Fields","asset_description":{"type":5,"icon_url":"","name_color":"red"}},
              {"hash_name":"{{{longName}}}"}
            ]}
            """));

        SteamGameCataloguePage page = (await CreateSource("tf2").ReadPageAsync("tf2", 0, CancellationToken.None))!;

        Assert.Equal(3, page.SkippedRowCount);
        Assert.Equal(7, page.NextOffset);
        Assert.Equal(["No Description", "Odd Fields", longName], page.Items.Select(item => item.MarketHashName));
        Assert.All(page.Items, item => Assert.True(item is { ItemType: null, ImageSourceUrl: null, NameColourHex: null }));
        Assert.Equal(64, page.Items[2].SourceKey.Length);
    }

    [Theory]
    [InlineData("""{"success":false}""")]
    [InlineData("""{"success":true,"results":[]}""")]
    [InlineData("""{"success":true,"total_count":10,"results":[]}""")]
    [InlineData("not json")]
    public async Task AnUnusableAnswerFails(string body)
    {
        handler.Map(HttpMethod.Get, PagePath("440", 0), WriteTemporary(body));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateSource("tf2").ReadPageAsync("tf2", 0, CancellationToken.None));
    }

    [Fact]
    public async Task TooManyRequestsPausesEveryGame()
    {
        handler.MapStatus(HttpMethod.Get, PagePath("440", 0), HttpStatusCode.TooManyRequests);
        ISteamGameCatalogueSource source = CreateSource("tf2", "rust");

        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(() => source.ReadPageAsync("tf2", 0, CancellationToken.None));
        await Assert.ThrowsAsync<ConnectorPausedException>(() => source.ReadPageAsync("rust", 0, CancellationToken.None));

        Assert.Equal(SteamCommunityMarketConnector.StaticConnectorName, exception.ConnectorName);
        Assert.Single(handler.ReceivedRequests);
    }

    [Fact]
    public async Task NoRequestIsSentForAGameThatIsSwitchedOffOrUnknown()
    {
        ISteamGameCatalogueSource source = CreateSource("rust");

        Assert.Null(await source.ReadPageAsync("dota2", 0, CancellationToken.None));
        Assert.Null(await source.ReadPageAsync("unknown", 0, CancellationToken.None));
        Assert.Empty(handler.ReceivedRequests);
    }

    [Fact]
    public async Task TheShippedConfigurationSendsNothing()
    {
        ISteamGameCatalogueSource source = CreateSource(new Dictionary<string, string?>());

        foreach (string gameSlug in new[] { "rust", "dota2", "tf2" })
        {
            Assert.Null(await source.ReadPageAsync(gameSlug, 0, CancellationToken.None));
        }

        Assert.Empty(handler.ReceivedRequests);
    }

    [Theory]
    [InlineData("Rust", "rust", "252490", "rust")]
    [InlineData("Dota2", "dota2", "570", "dota2")]
    [InlineData("TeamFortress2", "tf2", "440", "tf2")]
    public void TheGameFragmentShipsEveryPriceSourceSwitchedOff(string fragmentName, string gameSlug, string steamKey, string waxpeerKey)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", $"Ingestion.Game.{fragmentName}.json"), optional: false)
            .Build();

        IConfigurationSection steam = configuration.GetSection($"Connectors:SteamCommunityMarket:Games:{gameSlug}");
        IConfigurationSection waxpeer = configuration.GetSection($"Connectors:Waxpeer:Games:{gameSlug}");
        Assert.False(steam.GetValue<bool?>("Enabled"));
        Assert.False(waxpeer.GetValue<bool?>("Enabled"));
        Assert.Equal(steamKey, steam["SourceGameKey"]);
        Assert.Equal(waxpeerKey, waxpeer["SourceGameKey"]);
        Assert.Equal(43200, steam.GetValue<int>("PollingIntervalSeconds"));
    }

    private static string PagePath(string applicationIdentifier, int offset) =>
        $"/market/search/render/?appid={applicationIdentifier}&norender=1&start={offset}&count=100&sort_column=name&sort_dir=asc";

    private static string Fixture(string folder) =>
        Path.Combine(AppContext.BaseDirectory, "Connectors", "SteamGameCatalogue", "Fixtures", folder, "search-render-documentation-example.json");

    private string WriteTemporary(string content)
    {
        string path = Path.Combine(temporaryFolder, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, content);
        return path;
    }

    private ISteamGameCatalogueSource CreateSource(params string[] enabledGameSlugs)
    {
        Dictionary<string, string?> overrides = new() { ["Connectors:SteamGameCatalogue:Enabled"] = "true" };
        foreach (string gameSlug in enabledGameSlugs)
        {
            overrides[$"Connectors:SteamGameCatalogue:Games:{gameSlug}:Enabled"] = "true";
        }

        return CreateSource(overrides);
    }

    private ISteamGameCatalogueSource CreateSource(Dictionary<string, string?> overrides)
    {
        overrides["Connectors:SteamCommunityMarket:RateLimit:TokenLimit"] = "1000";
        string configurationFolder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.SteamCommunityMarket.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.SteamGameCatalogue.json"), optional: false)
            .AddInMemoryCollection(overrides)
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero)));
        services.AddSteamCommunityMarketConnector(configuration);
        services.AddSteamGameCatalogue(configuration);
        services.AddHttpClient(SteamCommunityMarketConnector.StaticConnectorName).ConfigurePrimaryHttpMessageHandler(() => handler);

        ServiceProvider provider = services.BuildServiceProvider();
        providers.Add(provider);
        return provider.GetRequiredService<ISteamGameCatalogueSource>();
    }
}
