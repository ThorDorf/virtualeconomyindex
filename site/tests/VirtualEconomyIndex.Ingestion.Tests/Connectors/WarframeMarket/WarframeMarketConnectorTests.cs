using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.WarframeMarket;

/// <summary>The prices, items, sets and trades are those of the live sources, cut down to a few rows; the names of players are removed.</summary>
public sealed class WarframeMarketConnectorTests : IDisposable
{
    private readonly RecordedResponseHandler handler = new();
    private readonly ServiceProvider provider;

    public WarframeMarketConnectorTests()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.WarframeMarket.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connectors:WarframeMarket:RateLimit:TokenLimit"] = "1000",
                ["Connectors:RelicsRun:RateLimit:TokenLimit"] = "1000",
                ["Connectors:WarframeMarket:ItemsPerPoll"] = "3",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(ConnectorTestHarness.StartTime));
        services.AddWarframeMarketConnector(configuration);
        services.AddHttpClient("WarframeMarket").ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddHttpClient("RelicsRun").ConfigurePrimaryHttpMessageHandler(() => handler);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private WarframeMarketClient Client => provider.GetRequiredService<WarframeMarketClient>();

    public void Dispose()
    {
        provider.Dispose();
        handler.Dispose();
    }

    [Fact]
    public async Task The_price_is_the_lowest_sell_order_of_the_asked_rank_and_no_player_name_is_kept()
    {
        Map("/v2/orders/item/arcane_energize/top?rank=5", "orders-2026-12-21.json");
        Map("/v2/orders/item/frost_prime_set/top", "orders-none-constructed.json");
        handler.MapStatus(HttpMethod.Get, "/v2/orders/item/gone/top", HttpStatusCode.NotFound);

        var observations = await PollAsync(null, "frost_prime_set", "gone", "arcane_energize:5");

        Assert.Equal(["arcane_energize:5", "frost_prime_set", "gone"], observations.Select(observation => observation.ExternalItemIdentifier));
        Assert.Equal([120m, null, null], observations.Select(observation => observation.LowestPrice));
        Assert.Equal([82m, null, null], observations.Select(observation => observation.HighestBuyOrderPrice));
        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        Assert.All(observations, observation => Assert.Equal("PLATINUM", observation.CurrencyCode));
        Assert.DoesNotContain("player removed", string.Concat(observations), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_poll_stops_after_its_items_and_the_next_one_goes_on_and_then_starts_again()
    {
        foreach (var item in new[] { "a", "b", "c", "d" })
        {
            Map($"/v2/orders/item/{item}/top", "orders-2026-12-21.json");
        }

        var first = await PollAsync(null, "d", "b", "a", "c");
        Assert.Equal(["a", "b", "c"], first.Select(observation => observation.ExternalItemIdentifier));

        // The list has another order now; the position does not depend on it.
        var second = await PollAsync(first[^1].NextResumeCursor, "a", "b", "c", "d");
        Assert.Equal(["d"], second.Select(observation => observation.ExternalItemIdentifier));

        var third = await PollAsync(second[^1].NextResumeCursor, "a", "b", "c", "d");
        Assert.Equal(["a", "b", "c"], third.Select(observation => observation.ExternalItemIdentifier));
    }

    [Fact]
    public async Task An_item_without_a_readable_answer_does_not_hold_up_the_others()
    {
        handler.MapStatus(HttpMethod.Get, "/v2/orders/item/a/top", HttpStatusCode.BadRequest);
        Map("/v2/orders/item/b/top", "orders-2026-12-21.json");
        Map("/v2/orders/item/c/top", "not-json-constructed.json");

        Assert.Equal(["b"], (await PollAsync(null, "a", "b", "c")).Select(observation => observation.ExternalItemIdentifier));
        await Assert.ThrowsAsync<HttpRequestException>(() => PollAsync(null, "c"));
    }

    [Fact]
    public async Task Too_many_requests_pauses_and_an_empty_list_asks_for_nothing()
    {
        Assert.Empty(await PollAsync(null));
        Assert.Empty(handler.ReceivedRequests);

        handler.MapStatus(HttpMethod.Get, "/v2/orders/item/a/top", HttpStatusCode.TooManyRequests);
        await Assert.ThrowsAsync<ConnectorPausedException>(() => PollAsync(null, "a", "b"));
        Assert.Single(handler.ReceivedRequests);
    }

    [Fact]
    public async Task Items_with_several_versions_or_without_a_name_are_left_out()
    {
        Map("/v2/items", "items-2026-12-22.json");

        var items = await Client.GetItemsAsync(CancellationToken.None);

        Assert.Equal(["Loki Prime Neuroptics Blueprint", "Flame Gland"], items.Select(item => item.Name));
        Assert.Equal([null, 3], items.Select(item => item.MaximumRank));
        Assert.Equal(["Prime parts", "Mods"], items.Select(item => WarframeCategories.GetCategoryName(item.Tags)));
    }

    [Fact]
    public async Task The_parts_of_a_set_come_with_their_quantity_and_without_the_set()
    {
        Map("/v2/item/akjagara_prime_set/set", "set-2026-12-22.json");

        Assert.Equal(
            [new WarframeSetPart("akjagara_prime_barrel", 2), new WarframeSetPart("akjagara_prime_blueprint", 1)],
            await Client.GetSetPartsAsync("akjagara_prime_set", CancellationToken.None));
    }

    [Fact]
    public async Task Only_closed_trades_count_and_a_day_that_is_not_published_is_null()
    {
        Map("/history/price_history_2025-12-25.json", "trades-2025-12-25.json");
        handler.MapStatus(HttpMethod.Get, "/history/price_history_2025-12-26.json", HttpStatusCode.NotFound);

        Assert.Equal(
            [
                new WarframeDailyTrade("Arcane Barrier", 5, 28.163m, 49),
                new WarframeDailyTrade("Arcane Barrier", 0, 3.724m, 29),
                new WarframeDailyTrade("Gara Prime Set", null, 71.846m, 136),
            ],
            await Client.GetDailyTradesAsync(new DateOnly(2025, 12, 25), CancellationToken.None));
        Assert.Null(await Client.GetDailyTradesAsync(new DateOnly(2025, 12, 26), CancellationToken.None));
    }

    private void Map(string path, string file) => handler.Map(HttpMethod.Get, path, FixturePath.For("WarframeMarket", file));

    private async Task<List<MarketplaceObservation>> PollAsync(string? cursor, params string[] itemIdentifiers)
    {
        var context = new ConnectorFetchContext("warframe", "warframe", ConnectorTestHarness.StartTime.UtcDateTime, [], cursor, itemIdentifiers);
        List<MarketplaceObservation> observations = [];
        await foreach (var observation in provider.GetRequiredService<WarframeMarketConnector>().FetchAsync(context, CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }
}
