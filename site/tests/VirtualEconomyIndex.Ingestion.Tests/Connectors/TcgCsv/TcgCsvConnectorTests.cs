using System.Text;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.TcgCsv;

/// <summary>The Pokémon fixtures are written from the documentation with invented prices. The Yu-Gi-Oh! fixtures are shortened real answers of 22 December 2026.</summary>
public sealed class TcgCsvConnectorTests : IDisposable
{
    private const string Name = "TcgCsv";
    private const string YuGiOhName = "TcgCsvYuGiOh";
    private const string LastUpdatedPath = "/last-updated.txt";
    private const string EvolvingSkiesPricesPath = "/tcgplayer/3/2848/prices";
    private const string ArchivePath = "/archive/tcgplayer/prices-2026-12-31.ppmd.7z";

    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("tcgcsv-").FullName;
    private readonly RecordedResponseHandler handler = new();
    private readonly FakeTimeProvider clock = new(Now);
    private readonly ServiceProvider provider;

    public TcgCsvConnectorTests()
    {
        var configurationFolder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.TcgCsv.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.TcgCsvYuGiOh.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Connectors:TcgCsv:Enabled"] = "true", ["Connectors:TcgCsv:RateLimit:TokenLimit"] = "1000", ["Connectors:TcgCsvYuGiOh:RateLimit:TokenLimit"] = "1000" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<IConnectorDataDirectory>(new FixedDataDirectory(folder));
        services.AddTcgCsvConnectors(configuration);
        services.AddHttpClient(Name).ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddHttpClient(YuGiOhName).ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddHttpClient("TcgCsvArchive").ConfigurePrimaryHttpMessageHandler(() => handler);
        provider = services.BuildServiceProvider();

        MapBuild("2026-12-31T20:05:00+0000");
        handler.Map(HttpMethod.Get, "/tcgplayer/3/groups", FixturePath.For(Name, "groups-constructed.json"));
        handler.Map(HttpMethod.Get, "/tcgplayer/3/604/products", FixturePath.For(Name, "products-base-set-constructed.json"));
        handler.Map(HttpMethod.Get, "/tcgplayer/3/604/prices", FixturePath.For(Name, "prices-base-set-constructed.json"));
        handler.Map(HttpMethod.Get, "/tcgplayer/3/2848/products", FixturePath.For(Name, "products-evolving-skies-constructed.json"));
        handler.Map(HttpMethod.Get, EvolvingSkiesPricesPath, FixturePath.For(Name, "prices-evolving-skies-constructed.json"));
        handler.Map(HttpMethod.Get, "/tcgplayer/3/2374/products", FixturePath.For(Name, "products-miscellaneous-constructed.json"));
        handler.Map(HttpMethod.Get, "/tcgplayer/3/2374/prices", FixturePath.For(Name, "prices-miscellaneous-constructed.json"));
    }

    private TcgCsvConnector Connector => provider.GetRequiredService<TcgCsvConnector>();

    public void Dispose()
    {
        provider.Dispose();
        handler.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task EveryFinishOfEveryReleasedSetGivesOneObservationWithItsMarketPrice()
    {
        var prepared = await PrepareAsync(null);

        Assert.Equal(SnapshotPreparationStatus.Ready, prepared.Status);
        var observations = await FetchAsync(prepared.ResumeCursor);
        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));

        // Six cards of each set, the booster box and the tin; the code cards, the finish without a price, the jumbo cards, the set that
        // is not out yet and two prices far below the cheapest offer are left out.
        Assert.Equal(14, observations.Count);
        var charizard = Assert.Single(observations, observation => observation.ExternalItemIdentifier!.StartsWith("42004:", StringComparison.Ordinal));
        Assert.Equal("42004:Unlimited Holofoil", charizard.ExternalItemIdentifier);
        Assert.Equal(420.25m, charizard.LowestPrice);
        Assert.Equal("USD", charizard.CurrencyCode);
        Assert.Equal("https://www.tcgplayer.com/product/42004", charizard.ListingUrl);
    }

    [Fact]
    public async Task ACardCarriesItsSetNumberAndRarityWithoutRepeatingTheNumberInItsName()
    {
        await PrepareAsync(null);

        var cards = await ReadCardsAsync();

        var umbreon = cards.Single(card => card.ProductIdentifier == 246701);
        Assert.Equal("Umbreon VMAX (Alternate Art Secret)", umbreon.Name);
        Assert.Equal("215/203", umbreon.Number);
        Assert.Equal("Evolving Skies", umbreon.SetName);
        Assert.Equal("Secret Rare", umbreon.Rarity);
        Assert.Equal("Darkness", umbreon.CardType);
        Assert.Equal(new DateOnly(2021, 8, 27), umbreon.SetReleasedOn);
    }

    [Fact]
    public async Task ASealedProductHasNoNumberAndAGroupThatIsNoSetGivesOnlySealedProducts()
    {
        await PrepareAsync(null);

        var sealedProducts = (await ReadCardsAsync()).Where(card => card.IsSealed).OrderBy(card => card.ProductIdentifier).ToList();

        Assert.Equal(["Base Set Booster Box", "Kanto Power Mini Tin"], sealedProducts.Select(product => product.Name));
        Assert.All(sealedProducts, product => Assert.Empty(product.Number));
        Assert.Equal("Base Set", sealedProducts[0].SetName);
        Assert.DoesNotContain(await ReadCardsAsync(), card => card.Name.Contains("Jumbo", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Charizard ex - 199/165", "199/165", "Charizard ex")]
    [InlineData("Pikachu - 6/12", "006/012", "Pikachu")]
    [InlineData("Oshawott - 27/114 (Cosmos Holo)", "027/114", "Oshawott (Cosmos Holo)")]
    [InlineData("Umbreon (H29)", "H29/H32", "Umbreon")]
    [InlineData("Lugia EX (Team Plasma) (134 Full Art)", "134/135", "Lugia EX (Team Plasma) (Full Art)")]
    [InlineData("Gengar - SWSH241 (Prerelease) (Staff)", "SWSH241", "Gengar (Prerelease) (Staff)")]
    [InlineData("Pikachu (World Championships 2026)", "026/100", "Pikachu (World Championships 2026)")]
    [InlineData("Porygon2", "002/100", "Porygon2")]
    public void TheNumberIsRemovedFromACardName(string name, string number, string expected) =>
        Assert.Equal(expected, TcgCsvResponseParser.RemoveNumber(name, number));

    [Theory]
    [InlineData("SWSH07: Evolving Skies", "Evolving Skies")]
    [InlineData("ME: 30th Celebration", "30th Celebration")]
    [InlineData("SM - Team Up", "Team Up")]
    [InlineData("Hidden Fates: Shiny Vault", "Hidden Fates: Shiny Vault")]
    [InlineData("XY Trainer Kit: Latias & Latios", "XY Trainer Kit: Latias & Latios")]
    public void OnlyASeriesCodeIsRemovedFromASetName(string name, string expected) =>
        Assert.Equal(expected, TcgCsvResponseParser.GetDisplayName(name));

    [Fact]
    public async Task ASecondCardGameHasItsOwnSnapshotWithAPricePerEdition()
    {
        await PrepareAsync(null);
        handler.Map(HttpMethod.Get, "/tcgplayer/2/groups", FixturePath.For(Name, "groups-yu-gi-oh-recorded.json"));
        foreach (var set in new[] { "330", "22881", "23050" })
        {
            handler.Map(HttpMethod.Get, $"/tcgplayer/2/{set}/products", FixturePath.For(Name, $"products-yu-gi-oh-{set}-recorded.json"));
            handler.Map(HttpMethod.Get, $"/tcgplayer/2/{set}/prices", FixturePath.For(Name, $"prices-yu-gi-oh-{set}-recorded.json"));
        }

        var connector = provider.GetRequiredService<TcgCsvYuGiOhConnector>();
        var context = new ConnectorFetchContext("yu-gi-oh", string.Empty, Now.UtcDateTime, [], null);
        var prepared = await connector.PrepareSnapshotAsync(context, Now.UtcDateTime.AddSeconds(45), CancellationToken.None);

        Assert.Equal(SnapshotPreparationStatus.Ready, prepared.Status);
        var cards = await ReadCardsAsync(YuGiOhName);
        Assert.Equal(14, (await ReadCardsAsync()).Count);

        // Without the booster packs and the set of 2027; the card without a price is kept for naming only.
        Assert.Equal(21, cards.Count);
        Assert.Empty(cards.Single(card => card.Number == "LOB-EN116").Prices);
        var exodia = cards.Single(card => card.Number == "LOB-124");
        Assert.Equal("Exodia the Forbidden One", exodia.Name);
        Assert.Equal("The Legend of Blue Eyes White Dragon", exodia.SetName);
        Assert.Equal("Ultra Rare", exodia.Rarity);
        Assert.Equal([673.33m, 63.36m], exodia.Prices.OrderBy(price => price.Finish, StringComparer.Ordinal).Select(price => price.MarketPrice));
        Assert.Equal("Tri-Horned Dragon", cards.Single(card => card.Number == "LOB-EN000").Name);
    }

    [Fact]
    public async Task TheSameBuildIsNotReadAgainAndANewOneIs()
    {
        var first = await PrepareAsync(null);
        var requestCount = handler.ReceivedRequests.Count;

        var unchanged = await PrepareAsync(first.ResumeCursor);
        Assert.Equal(SnapshotPreparationStatus.Ready, unchanged.Status);
        Assert.Equal(requestCount + 1, handler.ReceivedRequests.Count);

        MapBuild("2027-01-01T20:05:00+0000");
        await PrepareAsync(unchanged.ResumeCursor);
        Assert.Equal(requestCount + 1 + requestCount, handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task ASetThatKeepsFailingIsPassedWithItsFormerPrices()
    {
        var first = await PrepareAsync(null);
        MapBuild("2027-01-01T20:05:00+0000");
        handler.MapStatus(HttpMethod.Get, EvolvingSkiesPricesPath, HttpStatusCode.NotFound);

        var second = await PrepareAsync(first.ResumeCursor);
        var third = await PrepareAsync(second.ResumeCursor);
        Assert.Equal([SnapshotPreparationStatus.InProgress, SnapshotPreparationStatus.InProgress], new[] { second.Status, third.Status });
        var last = await PrepareAsync(third.ResumeCursor);

        Assert.Equal(SnapshotPreparationStatus.Ready, last.Status);
        Assert.Equal(14, (await ReadCardsAsync()).Count);

        // The set before it was read once and not again after each failure.
        Assert.Equal(2, handler.ReceivedRequests.Count(request => request.RequestUri!.AbsolutePath == "/tcgplayer/3/604/prices"));
    }

    [Fact]
    public async Task ASourceThatStoppedPublishingFailsThePollSoItsPricesExpire()
    {
        var first = await PrepareAsync(null);
        clock.Advance(TimeSpan.FromDays(4));

        await Assert.ThrowsAsync<InvalidDataException>(() => PrepareAsync(first.ResumeCursor));
    }

    [Fact]
    public async Task ANearDeadlineLeavesTheRestForTheNextStep()
    {
        var started = await Connector.PrepareSnapshotAsync(CreateContext(null), Now.UtcDateTime, CancellationToken.None);
        Assert.Equal(SnapshotPreparationStatus.InProgress, started.Status);
        Assert.False(provider.GetRequiredKeyedService<TcgCsvSnapshot>(Name).Exists);

        var finished = await PrepareAsync(started.ResumeCursor);

        Assert.Equal(SnapshotPreparationStatus.Ready, finished.Status);
        Assert.Equal(14, (await ReadCardsAsync()).Count);
    }

    [Fact]
    public async Task APriceFarBelowTheCheapestOfferIsLeftOver()
    {
        const string body = """
            {"results":[
              {"productId":1,"subTypeName":"1st Edition","lowPrice":100000,"marketPrice":500},
              {"productId":2,"subTypeName":"1st Edition","lowPrice":1500,"marketPrice":500},
              {"productId":3,"subTypeName":"1st Edition","lowPrice":null,"marketPrice":500},
              {"productId":4,"subTypeName":"1st Edition","marketPrice":500},
              {"productId":5,"subTypeName":"1st Edition","lowPrice":20,"marketPrice":500}]}
            """;

        var prices = await TcgCsvResponseParser.ParsePricesAsync(new MemoryStream(Encoding.UTF8.GetBytes(body)), 3m, CancellationToken.None);

        Assert.Equal([2, 3, 4, 5], prices.Select(price => price.ProductIdentifier));
    }

    [Fact]
    public async Task ADayOfTheArchiveGivesThePricesOfTheWantedCardGamesOnly()
    {
        handler.Map(HttpMethod.Get, ArchivePath, FixturePath.For(Name, "prices-2026-12-31-constructed.ppmd.7z"));

        var prices = await provider.GetRequiredService<ITcgCsvArchiveClient>().GetPricesAsync(new DateOnly(2026, 12, 31), [3, 2], CancellationToken.None);

        Assert.NotNull(prices);
        Assert.Equal([2, 3], prices.Select(category => category.Key).Order());
        Assert.Equal(118.91m, prices[2].Single(price => price.ExternalItemIdentifier == "21792:Unlimited").MarketPrice);
        Assert.Equal(13, prices[3].Count());
        Assert.Equal(210.12m, Assert.Single(prices[3], price => price.ProductIdentifier == 42004).MarketPrice);
        Assert.Equal(600m, prices[3].Single(price => price.ExternalItemIdentifier == "246701:Holofoil").MarketPrice);
        Assert.Empty(Directory.EnumerateFiles(folder, "archive-*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ARefusedArchiveDoesNotPauseTheDailyPrices()
    {
        handler.MapStatus(HttpMethod.Get, ArchivePath, HttpStatusCode.Forbidden);

        var refused = await Assert.ThrowsAsync<HttpRequestException>(
            () => provider.GetRequiredService<ITcgCsvArchiveClient>().GetPricesAsync(new DateOnly(2026, 12, 31), [3, 2], CancellationToken.None));

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(SnapshotPreparationStatus.Ready, (await PrepareAsync(null)).Status);
    }

    [Fact]
    public async Task ADayWithoutAFileIsNoErrorAndABrokenFileIs()
    {
        var client = provider.GetRequiredService<ITcgCsvArchiveClient>();
        handler.MapStatus(HttpMethod.Get, ArchivePath, HttpStatusCode.NotFound);
        Assert.Null(await client.GetPricesAsync(new DateOnly(2026, 12, 31), [3, 2], CancellationToken.None));

        var whole = await File.ReadAllBytesAsync(FixturePath.For(Name, "prices-2026-12-31-constructed.ppmd.7z"));
        foreach (var content in new[] { "<html>Busy</html>"u8.ToArray(), whole[..(whole.Length / 2)], [] })
        {
            var broken = Path.Combine(folder, Guid.NewGuid().ToString("N"));
            await File.WriteAllBytesAsync(broken, content);
            handler.Map(HttpMethod.Get, ArchivePath, broken);
            await Assert.ThrowsAsync<InvalidDataException>(() => client.GetPricesAsync(new DateOnly(2026, 12, 31), [3, 2], CancellationToken.None));
        }
    }

    private static ConnectorFetchContext CreateContext(string? cursor) => new("pokemon", string.Empty, Now.UtcDateTime, [], cursor);

    private Task<SnapshotPreparation> PrepareAsync(string? cursor) =>
        Connector.PrepareSnapshotAsync(CreateContext(cursor), Now.UtcDateTime.AddSeconds(45), CancellationToken.None);

    private async Task<List<MarketplaceObservation>> FetchAsync(string? cursor)
    {
        var observations = new List<MarketplaceObservation>();
        await foreach (var observation in Connector.FetchAsync(CreateContext(cursor), CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }

    private async Task<List<TcgCsvCard>> ReadCardsAsync(string connectorName = Name)
    {
        var cards = new List<TcgCsvCard>();
        await foreach (var card in provider.GetRequiredKeyedService<TcgCsvSnapshot>(connectorName).ReadCardsAsync(CancellationToken.None))
        {
            cards.Add(card);
        }

        return cards;
    }

    private void MapBuild(string build)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(file, build);
        handler.Map(HttpMethod.Get, LastUpdatedPath, file);
    }

    private sealed class FixedDataDirectory(string root) : IConnectorDataDirectory
    {
        public string GetDirectory(string connectorName) => Directory.CreateDirectory(Path.Combine(root, connectorName)).FullName;
    }
}
