using System.Net;
using VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.HypixelSkyBlock;

/// <summary>The fixture was recorded on 22 December 2026 and cut to six products; two values were changed: its time, to one minute before the test clock, and the purchases of Vampiric Vitality IX, from 0 to 19.</summary>
public sealed class HypixelSkyBlockConnectorTests
{
    private const string BazaarPath = "/v2/skyblock/bazaar";

    [Fact]
    public async Task ThePriceIsTheCheapestOfferInCoins()
    {
        using var harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, BazaarPath, FixturePath.For("HypixelSkyBlock", "bazaar-2026-12-22.json"));

        var observations = await harness.FetchAllAsync();

        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        Assert.All(observations, observation => Assert.Equal("SKYCOINS", observation.CurrencyCode));
        var diamond = observations.Single(observation => observation.ExternalItemIdentifier == "ENCHANTED_DIAMOND");
        Assert.Equal(1464.1m, diamond.LowestPrice);
        Assert.Equal(1261.7m, diamond.HighestBuyOrderPrice);
        Assert.Equal(1678999, diamond.Quantity);
        Assert.Null(diamond.SalesCountLast24Hours);

        // The source writes LOG:2; a colon cannot stand in a configuration key.
        Assert.Equal(28.9m, observations.Single(observation => observation.ExternalItemIdentifier == "LOG-2").LowestPrice);

        // Left out: a product without an offer, and one that was bought 19 times in seven days, one too few.
        Assert.Equal(4, observations.Count);
    }

    [Fact]
    public async Task AnOldAnswerFailsThePoll()
    {
        using var harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, BazaarPath, FixturePath.For("HypixelSkyBlock", "bazaar-2026-12-22.json"));
        harness.TimeProvider.Advance(TimeSpan.FromHours(2));

        await Assert.ThrowsAsync<HttpRequestException>(() => harness.FetchAllAsync());
    }

    [Fact]
    public async Task AnAnswerWithoutPricesFailsThePollInsteadOfDelistingEveryItem()
    {
        var file = Path.GetTempFileName();
        await File.WriteAllTextAsync(file, """{"success":true,"lastUpdated":1798804740000,"products":{}}""");
        using var harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, BazaarPath, file);

        await Assert.ThrowsAsync<HttpRequestException>(() => harness.FetchAllAsync());
        File.Delete(file);
    }

    [Fact]
    public async Task TooManyRequestsPauses()
    {
        using var harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, BazaarPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using var harness = CreateHarness(enabled: false);

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    private static ConnectorTestHarness<HypixelSkyBlockConnector> CreateHarness(bool enabled = true) =>
        ConnectorTestHarness.Create<HypixelSkyBlockConnector>(
            (services, configuration) => services.AddHypixelSkyBlockConnector(configuration),
            new Dictionary<string, string?> { ["Connectors:HypixelSkyBlock:Enabled"] = enabled ? "true" : "false" });
}
