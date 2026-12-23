using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob.MarketCapitalisationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MarketCapitalisationJob;

/// <summary>
/// <c>MarketCapitalisationJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). Each test runs the
/// job with its own clock. The hand-made scenarios remove every reference price and daily row of the sample data first, so the
/// expected values are the sums of a few prepared variants. The class resets the database when it finishes.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketCapitalisationJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;
    private static readonly DateTime Midnight = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2027, 1, 1);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        await RunJobAsync(SampleNow.AddMinutes(10));
        var rowCountAfterFirstRun = await ScalarAsync("SELECT COUNT(*) FROM market_capitalisation_snapshots");
        var checksum = await ChecksumAsync();

        await RunJobAsync(SampleNow.AddMinutes(10));

        Assert.True(await ScalarAsync($"SELECT COUNT(*) FROM market_capitalisation_snapshots WHERE snapshot_at_utc = '{SampleNow:yyyy-MM-dd HH:mm:ss}' AND scope_type = 'Category'") > 0);
        Assert.Equal(rowCountAfterFirstRun, await ScalarAsync("SELECT COUNT(*) FROM market_capitalisation_snapshots"));
        Assert.Equal(checksum, await ChecksumAsync());
    }

    [Fact]
    public async Task No_total_supply_is_invented_so_the_estimated_capitalisation_of_the_sample_data_is_null()
    {
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM item_variants WHERE estimated_supply IS NOT NULL"));

        await RunJobAsync(SampleNow.AddMinutes(10));

        Assert.True(await ScalarAsync("SELECT COUNT(*) FROM market_capitalisation_snapshots") > 0);
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM market_capitalisation_snapshots WHERE estimated_capitalisation IS NOT NULL"));
    }

    [Fact]
    public async Task A_daily_close_that_exists_in_the_sample_data_is_left_as_it_is()
    {
        var before = await ReadRowsAsync(Midnight);
        Assert.NotEmpty(before);
        Assert.All(before, row => Assert.True(row.IsDailyClose));

        await RunJobAsync(SampleNow.AddMinutes(10));

        // A game without items gets its own empty row; the sample row stays.
        var after = await ReadRowsAsync(Midnight);
        Assert.All(before, row => Assert.Contains(row, after));
    }

    [Fact]
    public async Task Every_scope_of_the_hourly_row_is_the_hand_computed_sum_and_the_window_is_seven_days_with_today_included()
    {
        var variants = await PrepareVariantsAsync();
        var (first, second, third, fourth) = (variants[0], variants[1], variants[2], variants[3]);

        // first: 10.00 x median(4, 6, 8) = 60.00; the 8-day-old total 1,000 is outside the window.
        await InsertReferencePriceAsync(first.Identifier, 10.00m, marketplaceCount: 3);
        await InsertDailyAsync(first.Identifier, Today, 8);
        await InsertDailyAsync(first.Identifier, Today.AddDays(-1), 6);
        await InsertDailyAsync(first.Identifier, Today.AddDays(-2), 4);
        await InsertDailyAsync(first.Identifier, Today.AddDays(-7), 1000);

        // second: 20.00 x 5 = 100.00. third: one marketplace, excluded. fourth: no price.
        await InsertReferencePriceAsync(second.Identifier, 20.00m, marketplaceCount: 2);
        await InsertDailyAsync(second.Identifier, Today, 5);
        await InsertReferencePriceAsync(third.Identifier, 5.00m, marketplaceCount: 1);
        await InsertDailyAsync(third.Identifier, Today, 100);
        await InsertDailyAsync(fourth.Identifier, Today, 3);

        await RunJobAsync(SampleNow.AddMinutes(10));

        var rows = await ReadRowsAsync(SampleNow);
        var expected = await ExpectedSumsAsync([(first, 60.00m), (second, 100.00m)]);
        Assert.Equal(160.00m, Assert.Single(rows, row => row.ScopeType == "Game" && row.ScopeIdentifier == first.GameIdentifier).ListedValue);
        Assert.All(rows, row =>
        {
            Assert.False(row.IsDailyClose);
            Assert.Equal(expected.GetValueOrDefault((row.ScopeType, row.ScopeIdentifier), 0m), row.ListedValue);
            Assert.Null(row.EstimatedCapitalisation);
        });

        var game = Assert.Single(rows, row => row.ScopeType == "Game" && row.ScopeIdentifier == first.GameIdentifier);
        Assert.Equal(2, game.PricedVariantCount);
        Assert.Equal(await ScalarAsync($"SELECT COUNT(*) FROM item_variants WHERE game_identifier = {first.GameIdentifier}"), game.VariantCount);
        Assert.True(first.ParentCategoryIdentifier is not null);
        var parent = Assert.Single(rows, row => row.ScopeType == "Category" && row.ScopeIdentifier == first.ParentCategoryIdentifier);
        Assert.True(parent.PricedVariantCount >= 1);
        Assert.True(parent.ListedValue >= 60.00m);
    }

    [Fact]
    public async Task The_daily_close_is_valued_from_yesterday_replaces_an_hourly_row_of_midnight_and_is_identical_after_any_number_of_runs()
    {
        var variants = await PrepareVariantsAsync();
        var (first, second, third) = (variants[0], variants[1], variants[2]);
        var yesterday = Today.AddDays(-1);

        // Yesterday's closes come from the hourly reference prices of that day, which the job's recomputation turns into daily rows.
        await InsertHourlyReferenceAsync(first.Identifier, yesterday.ToDateTime(new TimeOnly(3, 0)), 10.00m, marketplaceCount: 3, totalQuantity: 8);
        await InsertHourlyReferenceAsync(first.Identifier, yesterday.ToDateTime(new TimeOnly(15, 0)), 12.00m, marketplaceCount: 3, totalQuantity: 8);
        await InsertHourlyReferenceAsync(second.Identifier, yesterday.ToDateTime(new TimeOnly(20, 0)), 20.00m, marketplaceCount: 2, totalQuantity: 5);
        await InsertHourlyReferenceAsync(third.Identifier, yesterday.ToDateTime(new TimeOnly(20, 0)), 5.00m, marketplaceCount: 1, totalQuantity: 100);
        await InsertDailyAsync(first.Identifier, yesterday.AddDays(-1), 4, close: 11.00m, marketplaceCount: 3);
        await InsertDailyAsync(first.Identifier, yesterday.AddDays(-2), 6, close: 11.00m, marketplaceCount: 3);

        // The current price is 99.00 and must not be used for the close.
        await InsertReferencePriceAsync(first.Identifier, 99.00m, marketplaceCount: 3, changedAtUtc: Midnight.AddMinutes(10));
        await InsertReferencePriceAsync(second.Identifier, 21.00m, marketplaceCount: 2, changedAtUtc: Midnight.AddMinutes(10));
        await InsertReferencePriceAsync(third.Identifier, 5.00m, marketplaceCount: 1, changedAtUtc: Midnight.AddMinutes(10));

        // Nobody sells this one any more; the daily rollup still carries its last price forward.
        await InsertDailyAsync(variants[3].Identifier, yesterday, 7, close: 145080.00m, marketplaceCount: 2);

        // An hourly row of 00:00 (is_daily_close 0) shares the primary key of the close; the close replaces it.
        await ExecuteAsync("DELETE FROM market_capitalisation_snapshots WHERE snapshot_at_utc = @snapshot", ("@snapshot", Midnight));
        await ExecuteAsync(
            "INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, "
            + "estimated_capitalisation, variant_count, priced_variant_count) VALUES ('Game', @game, @snapshot, 0, 1, NULL, 1, 1)",
            ("@game", first.GameIdentifier),
            ("@snapshot", Midnight));

        await RunJobAsync(Midnight.AddMinutes(20));

        // first: 12.00 x median(4, 6, 8) = 72.00. second: 20.00 x 5 = 100.00. third: one marketplace.
        var closes = await ReadRowsAsync(Midnight);
        var expected = await ExpectedSumsAsync([(first, 72.00m), (second, 100.00m)]);
        Assert.All(closes, row =>
        {
            Assert.True(row.IsDailyClose);
            Assert.Equal(expected.GetValueOrDefault((row.ScopeType, row.ScopeIdentifier), 0m), row.ListedValue);
        });
        var game = Assert.Single(closes, row => row.ScopeType == "Game" && row.ScopeIdentifier == first.GameIdentifier);
        Assert.Equal(172.00m, game.ListedValue);
        Assert.Equal(2, game.PricedVariantCount);

        // Yesterday's data changes afterwards, and the job runs again in the same hour, in the next hour and in the afternoon.
        await InsertHourlyReferenceAsync(first.Identifier, yesterday.ToDateTime(new TimeOnly(22, 0)), 50.00m, marketplaceCount: 3, totalQuantity: 8);
        await ExecuteAsync("UPDATE reference_prices SET marketplace_count = 3 WHERE variant_identifier = @variant", ("@variant", second.Identifier));
        await RunJobAsync(Midnight.AddMinutes(40));
        await RunJobAsync(Midnight.AddHours(1).AddMinutes(5));
        await RunJobAsync(Midnight.AddHours(13).AddMinutes(5));

        Assert.Equal(closes, await ReadRowsAsync(Midnight));
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM market_capitalisation_snapshots WHERE snapshot_at_utc = '{Midnight:yyyy-MM-dd HH:mm:ss}' AND is_daily_close = 0"));
        Assert.NotEmpty(await ReadRowsAsync(Midnight.AddHours(13)));
    }

    [Fact]
    public async Task The_store_never_overwrites_a_daily_close_with_an_hourly_row_or_with_a_second_close()
    {
        await RunJobAsync(Midnight.AddMinutes(20));
        var closes = await ReadRowsAsync(Midnight);
        Assert.NotEmpty(closes);
        var changed = closes.Select(row => new VirtualEconomyIndex.Domain.Indexes.MarketCapitalisationSnapshot
        {
            ScopeType = Enum.Parse<VirtualEconomyIndex.Domain.Indexes.CapitalisationScopeType>(row.ScopeType),
            ScopeIdentifier = row.ScopeIdentifier,
            SnapshotAtUtc = Midnight,
            IsDailyClose = false,
            ListedValue = 1m,
            EstimatedCapitalisation = 2m,
            VariantCount = 3,
            PricedVariantCount = 4,
        }).ToList();

        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IMarketCapitalisationStore>();
        await store.UpsertHourlyAsync(changed, CancellationToken.None);
        await store.UpsertDailyCloseAsync(changed, CancellationToken.None);

        Assert.Equal(closes, await ReadRowsAsync(Midnight));
    }

    private async Task RunJobAsync(DateTime now)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(DateTime.SpecifyKind(now, DateTimeKind.Utc)));
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddMarketCapitalisationJob(fixture.SampleConfiguration);
            services.AddSingleton<TimeProvider>(clock);
            services.Configure<MarketCapitalisationJobOptions>(options => options.VariantsPerStatement = 2);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
    }

    /// <summary>
    /// Removes every reference price and daily row, then returns the first variant that has a category with a parent and the
    /// next three variants of the same game.
    /// </summary>
    private async Task<List<VariantScope>> PrepareVariantsAsync()
    {
        foreach (var table in new[] { "reference_price_daily", "reference_price_hourly", "reference_prices" })
        {
            await ExecuteAsync($"DELETE FROM {table}");
        }

        const string select = """
            SELECT variant.identifier, variant.game_identifier, item.item_class_identifier, item.category_identifier, category.parent_category_identifier
            FROM item_variants AS variant
            INNER JOIN items AS item ON item.identifier = variant.item_identifier
            LEFT JOIN item_categories AS category ON category.identifier = item.category_identifier
            """;
        var all = await ReadVariantScopesAsync(select + " ORDER BY variant.identifier");
        var first = all.First(variant => variant.ParentCategoryIdentifier is not null);
        var picked = new List<VariantScope> { first };
        picked.AddRange(all.Where(variant => variant.Identifier != first.Identifier && variant.GameIdentifier == first.GameIdentifier).Take(3));
        Assert.Equal(4, picked.Count);
        return picked;
    }

    /// <summary>The expected listed value of every scope: each variant adds its value to its game, item class, category and the parent of the category.</summary>
    private async Task<Dictionary<(string ScopeType, int ScopeIdentifier), decimal>> ExpectedSumsAsync(IEnumerable<(VariantScope Variant, decimal Value)> values)
    {
        var parents = new Dictionary<int, int?>();
        await using (var connection = fixture.CreateBulkConnection())
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT identifier, parent_category_identifier FROM item_categories";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                parents[reader.GetInt32(0)] = reader.IsDBNull(1) ? null : reader.GetInt32(1);
            }
        }

        var sums = new Dictionary<(string, int), decimal>();
        void Add((string, int) key, decimal value) => sums[key] = sums.GetValueOrDefault(key) + value;
        foreach (var (variant, value) in values)
        {
            Add(("Game", variant.GameIdentifier), value);
            Add(("ItemClass", variant.ItemClassIdentifier), value);
            for (int? category = variant.CategoryIdentifier; category is { } current; category = parents.GetValueOrDefault(current))
            {
                Add(("Category", current), value);
            }
        }

        return sums;
    }

    private async Task<List<VariantScope>> ReadVariantScopesAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statement from a constant.
        command.CommandText = statement;
#pragma warning restore CA2100
        var variants = new List<VariantScope>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            variants.Add(new VariantScope(
                reader.GetInt32(0),
                reader.GetInt16(1),
                reader.GetInt16(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)));
        }

        return variants;
    }

    private async Task<List<SnapshotRow>> ReadRowsAsync(DateTime snapshotAtUtc)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT scope_type, scope_identifier, is_daily_close, listed_value, estimated_capitalisation, variant_count, priced_variant_count "
            + "FROM market_capitalisation_snapshots WHERE snapshot_at_utc = @snapshot ORDER BY scope_type, scope_identifier";
        command.Parameters.AddWithValue("@snapshot", snapshotAtUtc);
        var rows = new List<SnapshotRow>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new SnapshotRow(
                reader.GetString(0),
                reader.GetInt32(1),
                reader.GetBoolean(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.GetInt32(5),
                reader.GetInt32(6)));
        }

        return rows;
    }

    private Task InsertReferencePriceAsync(int variant, decimal price, int marketplaceCount, DateTime? changedAtUtc = null)
    {
        return ExecuteAsync(
            "INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc) "
            + "VALUES (@variant, @price, @marketplaceCount, 10, 0, @changedAtUtc, @changedAtUtc)",
            ("@variant", variant),
            ("@price", price),
            ("@marketplaceCount", marketplaceCount),
            ("@changedAtUtc", changedAtUtc ?? SampleNow));
    }

    private Task InsertDailyAsync(int variant, DateOnly date, int totalQuantity, decimal close = 1.00m, int marketplaceCount = 2)
    {
        return ExecuteAsync(
            "INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, "
            + "marketplace_count, total_quantity, listed_value) VALUES (@variant, @date, @close, @close, @close, @close, "
            + "@marketplaceCount, @totalQuantity, 1)",
            ("@variant", variant),
            ("@date", date.ToDateTime(TimeOnly.MinValue)),
            ("@close", close),
            ("@marketplaceCount", marketplaceCount),
            ("@totalQuantity", totalQuantity));
    }

    private Task InsertHourlyReferenceAsync(int variant, DateTime bucketStartUtc, decimal price, int marketplaceCount, int totalQuantity)
    {
        return ExecuteAsync(
            "INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) "
            + "VALUES (@variant, @bucket, @price, @marketplaceCount, @totalQuantity)",
            ("@variant", variant),
            ("@bucket", bucketStartUtc),
            ("@price", price),
            ("@marketplaceCount", marketplaceCount),
            ("@totalQuantity", totalQuantity));
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task<long> ChecksumAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "CHECKSUM TABLE market_capitalisation_snapshots";
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return reader.GetInt64(1);
    }

    private async Task ExecuteAsync(string statement, params (string Name, object? Value)[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private sealed record VariantScope(int Identifier, short GameIdentifier, short ItemClassIdentifier, int? CategoryIdentifier, int? ParentCategoryIdentifier);

    private sealed record SnapshotRow(
        string ScopeType,
        int ScopeIdentifier,
        bool IsDailyClose,
        decimal ListedValue,
        decimal? EstimatedCapitalisation,
        int VariantCount,
        int PricedVariantCount);
}
