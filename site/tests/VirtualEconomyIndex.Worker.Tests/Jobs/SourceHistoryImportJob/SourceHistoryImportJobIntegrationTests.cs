using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SourceHistoryImportJob;

/// <summary><c>SourceHistoryImportJob</c> with its real store and writer against MySQL 8.4 and a stub client (rule 13).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SourceHistoryImportJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string SourceName = "StubHistory";

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_changes_no_row_and_the_second_run_makes_no_request()
    {
        var client = new StubClient();
        await RunToEndAsync(client);
        var requestCount = client.RequestedNames.Count;
        var checksums = await ChecksumsAsync();

        await RunToEndAsync(client);

        var variantCount = await ScalarAsync("SELECT COUNT(*) FROM item_variants WHERE market_hash_name IS NOT NULL");
        Assert.Equal(variantCount, requestCount);
        Assert.Equal(requestCount, client.RequestedNames.Count);
        Assert.Equal(1, client.StatisticsRequestCount);
        Assert.Equal(checksums, await ChecksumsAsync());
        Assert.Equal(variantCount * 2, await ScalarAsync("SELECT COUNT(*) FROM source_price_daily"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM source_sales_statistics WHERE window_days = 30 AND volume = 40"));
    }

    [Fact]
    public async Task Variants_of_the_open_cohort_come_first()
    {
        var expected = await ScalarAsync(
            "SELECT COUNT(DISTINCT variant.identifier) FROM item_variants AS variant "
            + "LEFT JOIN containers AS container ON container.item_identifier = variant.item_identifier "
            + "JOIN page_index_states AS page ON (page.page_type = 'Item' AND page.entity_identifier = variant.item_identifier) "
            + "OR (page.page_type = 'Variant' AND page.entity_identifier = variant.identifier) "
            + "OR (page.page_type = 'Container' AND page.entity_identifier = container.identifier) "
            + "JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier AND cohort.status = 'Open' "
            + "WHERE variant.market_hash_name IS NOT NULL");
        await using var provider = CreateProvider(new StubClient());
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISourceHistoryImportStore>();
        var game = await store.ReadGameAsync("cs2", CancellationToken.None);
        Assert.NotNull(game);
        var pages = await store.ReadCohortPagesAsync(game.Identifier, CancellationToken.None);

        var order = SourceHistoryImportOrder.Create(await store.ReadVariantsAsync(game.Identifier, CancellationToken.None), pages.Pages, minimumMarketplaces: 3);

        Assert.Equal("730", game.SourceGameKey);
        Assert.True(expected > 0);
        Assert.All(order.Take((int)expected), entry => Assert.Equal(0, entry.Position.Group));
        Assert.All(order.Skip((int)expected), entry => Assert.NotEqual(0, entry.Position.Group));
    }

    [Fact]
    public async Task A_variant_carries_its_priced_marketplaces_and_the_value_traded_in_thirty_days()
    {
        var variant = await ScalarAsync("SELECT MIN(summary.variant_identifier) FROM marketplace_listing_summaries AS summary JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier WHERE variant.market_hash_name IS NOT NULL AND summary.lowest_price IS NOT NULL");
        var expectedCount = await ScalarAsync(
            "SELECT COUNT(*) FROM marketplace_listing_summaries AS summary JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.is_displayed = 1 "
            + $"WHERE summary.lowest_price IS NOT NULL AND summary.variant_identifier = {variant}");
        await using var provider = CreateProvider(new StubClient());
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISourceHistoryWriter>().UpsertStatisticsAsync(
            [Statistic((int)variant, 7, 900), Statistic((int)variant, 30, 40)],
            CancellationToken.None);
        var store = scope.ServiceProvider.GetRequiredService<ISourceHistoryImportStore>();
        var game = await store.ReadGameAsync("cs2", CancellationToken.None);

        var read = (await store.ReadVariantsAsync(game!.Identifier, CancellationToken.None)).Single(candidate => candidate.VariantIdentifier == variant);

        Assert.True(expectedCount > 0);
        Assert.Equal((expectedCount, 100m), (read.PricedMarketplaceCount, read.TradedValue));

        static SourceSalesStatistic Statistic(int variantIdentifier, short days, int volume) => new()
        {
            VariantIdentifier = variantIdentifier,
            SourceName = "Stub",
            WindowDays = days,
            AveragePrice = 2.5m,
            Volume = volume,
            CurrencyCode = "USD",
            ObservedAtUtc = new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc),
        };
    }

    [Fact]
    public async Task The_most_sold_default_variants_of_a_game_are_read_in_order_and_up_to_the_limit()
    {
        await using var provider = CreateProvider(new StubClient());
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISourceHistoryImportStore>();
        var game = await store.ReadGameAsync("cs2", CancellationToken.None);
        var variants = (await store.ReadVariantsAsync(game!.Identifier, CancellationToken.None)).ToLookup(variant => variant.IsDefaultVariant);
        var defaults = variants[true].Take(3).Select(variant => variant.VariantIdentifier).ToList();
        await scope.ServiceProvider.GetRequiredService<ISourceHistoryWriter>().UpsertStatisticsAsync(
            [Sales(defaults[0], 30, 5), Sales(defaults[1], 30, 9), Sales(defaults[1], 90, 900), Sales(defaults[2], 30, 2), Sales(variants[false].First().VariantIdentifier, 30, 50)],
            CancellationToken.None);

        var read = await store.ReadVariantsOfOtherGameAsync(game.Identifier, 0, 2, CancellationToken.None);

        Assert.Equal([(defaults[1], 9), (defaults[0], 5)], read.Select(variant => (variant.VariantIdentifier, variant.SaleCount)));

        // The one with the most money listed comes first, however rarely it sells.
        var dearest = variants[true].OrderByDescending(variant => variant.ListedValue).ThenBy(variant => variant.VariantIdentifier).First().VariantIdentifier;
        read = await store.ReadVariantsOfOtherGameAsync(game.Identifier, 1, 2, CancellationToken.None);

        Assert.Equal((dearest, true), (read[0].VariantIdentifier, read[0].IsMostListed));
        Assert.False(read[1].IsMostListed);

        static SourceSalesStatistic Sales(int variantIdentifier, short days, int volume) => new()
        {
            VariantIdentifier = variantIdentifier,
            SourceName = "Stub",
            WindowDays = days,
            Volume = volume,
            CurrencyCode = "USD",
            ObservedAtUtc = new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc),
        };
    }

    [Fact]
    public async Task The_hero_and_the_set_of_an_item_are_added_to_its_attributes()
    {
        var variant = await ScalarAsync("SELECT MIN(identifier) FROM item_variants WHERE market_hash_name IS NOT NULL");
        const string Attributes = "(SELECT attributes FROM items WHERE identifier = (SELECT item_identifier FROM item_variants WHERE identifier = {0}))";
        var attributes = string.Format(CultureInfo.InvariantCulture, Attributes, variant);
        await ScalarAsync($"UPDATE items SET attributes = '{{\"kind\":\"Wearable\"}}' WHERE identifier = (SELECT item_identifier FROM item_variants WHERE identifier = {variant}); SELECT 1");
        await using var provider = CreateProvider(new StubClient());
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISourceHistoryImportStore>();

        await RunToEndAsync(new StubClient { Outfit = new SourceItemOutfit("Sand King", "Tunnel Raider", ["Arms", "Raider's Back"]) });

        Assert.Equal(1, await ScalarAsync(
            $"SELECT {attributes} = CAST('{{\"kind\":\"Wearable\",\"hero\":\"Sand King\",\"setName\":\"Tunnel Raider\",\"setParts\":[\"Arms\",\"Raider''s Back\"]}}' AS JSON)"));

        await store.WriteOutfitAsync((int)variant, new SourceItemOutfit("Lifestealer", null, []), CancellationToken.None);

        Assert.Equal(1, await ScalarAsync($"SELECT {attributes} = CAST('{{\"kind\":\"Wearable\",\"hero\":\"Lifestealer\"}}' AS JSON)"));
    }

    private async Task RunToEndAsync(StubClient client)
    {
        await using var provider = CreateProvider(client);
        string? savedState = null;
        for (var step = 0; step < 50; step++)
        {
            await using var scope = provider.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "SourceHistoryImportJob");
            var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
            var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, savedState), CancellationToken.None);
            if (result.IsComplete)
            {
                return;
            }

            savedState = result.SavedState;
        }

        Assert.Fail("The run did not end.");
    }

    private ServiceProvider CreateProvider(StubClient client)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SourceHistoryImportJob.json"), optional: false)
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.Configure<VirtualEconomyIndex.Ingestion.Shared.ConnectorOptions>(SourceName, options =>
            {
                // The clock of the fixture stands still, so a slower rate would end the run at the deadline.
                options.Enabled = true;
                options.RateLimit = new() { TokenLimit = 1000, TokensPerPeriod = 1000, PeriodSeconds = 1 };
            });
            services.AddSingleton<ISourceHistoryClient>(client);
            services.AddSourceHistoryImportJob(configuration);
        });
    }

    private async Task<string> ChecksumsAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("CHECKSUM TABLE source_price_daily, source_sales_statistics", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
        {
            values.Add(Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture)!);
        }

        return string.Join(",", values);
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Constant statements of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private sealed class StubClient : ISourceHistoryClient
    {
        public List<string> RequestedNames { get; } = [];

        public int StatisticsRequestCount { get; private set; }

        public SourceItemOutfit? Outfit { get; init; }

        string ISourceHistoryClient.SourceName => SourceName;

        public bool SupportsPerItemSeries => true;

        public Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken)
        {
            RequestedNames.Add(marketHashName);
            return Task.FromResult<IReadOnlyList<SourceDailyPoint>>(
            [
                new SourceDailyPoint(new DateOnly(2026, 11, 1), "MedianSale", 10m, "EUR", 5),
                new SourceDailyPoint(new DateOnly(2026, 11, 2), "MedianSale", 11m, "EUR", null),
            ]);
        }

        public async Task<SourceItemHistory> GetItemHistoryAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken) => new(
            new Dictionary<string, IReadOnlyList<SourceDailyPoint>> { [marketHashName] = await GetDailySeriesAsync(gameSlug, marketHashName, cancellationToken) },
            Outfit);

        public Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken)
        {
            StatisticsRequestCount++;
            return Task.FromResult<IReadOnlyList<SourceWindowStatistic>>(
            [
                new SourceWindowStatistic("AK-47 | Redline (Field-Tested)", 30, 28m, 35m, 31m, 31m, 40, "USD"),
                new SourceWindowStatistic("No such item", 30, 1m, 1m, 1m, 1m, 40, "USD"),
            ]);
        }
    }
}
