using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Writers.HourlyRollupWriter;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.SourceHistoryWriter;

#pragma warning disable CA2100 // Every statement is a constant of this test class; parameters carry the values.
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SourceHistoryWriterTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2027, 1, 5);
    private static readonly DateTime FirstImport = new(2027, 1, 6, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SecondImport = new(2027, 1, 7, 3, 0, 0, DateTimeKind.Utc);

    public async Task InitializeAsync() => await DeleteTestRowsAsync();

    public async Task DisposeAsync()
    {
        await DeleteTestRowsAsync();
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task Daily_rows_are_inserted()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ISourceHistoryWriter>();
        var variant = await ReadVariantAsync();

        await writer.UpsertDailyAsync([Daily(variant.Identifier, "TestInsert", 12.3456m, 7, FirstImport)], CancellationToken.None);

        Assert.Equal(1L, await ScalarAsync("SELECT COUNT(*) FROM source_price_daily WHERE source_name = 'TestInsert'"));
        var row = await ReadDailyAsync("TestInsert");
        Assert.Equal((12.3456m, "USD", 7, FirstImport.Ticks), (row.Price, row.Currency, row.Volume, row.ImportedAt.Ticks));
    }

    [Fact]
    public async Task A_repeated_day_replaces_price_volume_and_import_time_without_new_rows()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ISourceHistoryWriter>();
        var variant = await ReadVariantAsync();

        await writer.UpsertDailyAsync([Daily(variant.Identifier, "TestRepeat", 10m, 7, FirstImport)], CancellationToken.None);
        await writer.UpsertDailyAsync([Daily(variant.Identifier, "TestRepeat", 11.5m, null, SecondImport)], CancellationToken.None);

        Assert.Equal(1L, await ScalarAsync("SELECT COUNT(*) FROM source_price_daily WHERE source_name = 'TestRepeat'"));
        var row = await ReadDailyAsync("TestRepeat");
        Assert.Equal(11.5m, row.Price);
        Assert.Null(row.Volume);
        Assert.Equal(SecondImport.Ticks, row.ImportedAt.Ticks);
    }

    [Fact]
    public async Task Two_thousand_five_hundred_daily_rows_are_written_in_three_statements()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ISourceHistoryWriter>();
        var variant = await ReadVariantAsync();
        var rows = Enumerable.Range(0, 2500)
            .Select(index => Daily(variant.Identifier, "TestBulk" + index.ToString(CultureInfo.InvariantCulture), 1m, 1, FirstImport))
            .ToArray();
        using var counter = new MySqlCommandCounter();

        await counter.Measure(async () =>
        {
            await writer.UpsertDailyAsync(rows, CancellationToken.None);
            return 0;
        });

        var inserts = counter.CommandTexts.Where(text => text.TrimStart().StartsWith("INSERT INTO source_price_daily", StringComparison.Ordinal)).ToArray();
        Assert.Equal(3, inserts.Length);
        Assert.Equal(2500L, await ScalarAsync("SELECT COUNT(*) FROM source_price_daily WHERE source_name LIKE 'TestBulk%'"));
    }

    [Fact]
    public async Task Statistics_are_inserted_and_replaced_on_repeat()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ISourceHistoryWriter>();
        var variant = await ReadVariantAsync();

        await writer.UpsertStatisticsAsync([Statistic(variant.Identifier, "TestStatistic", 7, 1m, 2m, 3m, 4m, 5, FirstImport)], CancellationToken.None);
        await writer.UpsertStatisticsAsync([Statistic(variant.Identifier, "TestStatistic", 7, null, 20m, 30m, 40m, 50, SecondImport)], CancellationToken.None);

        Assert.Equal(1L, await ScalarAsync("SELECT COUNT(*) FROM source_sales_statistics WHERE source_name = 'TestStatistic'"));
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT minimum_price, maximum_price, average_price, median_price, volume, observed_at_utc "
            + "FROM source_sales_statistics WHERE source_name = 'TestStatistic'",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.True(reader.IsDBNull(0));
        Assert.Equal((20m, 30m, 40m, 50), (reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(3), reader.GetInt32(4)));
        Assert.Equal(SecondImport.Ticks, reader.GetDateTime(5).Ticks);
    }

    [Fact]
    public async Task Unknown_names_and_an_unknown_game_are_left_out()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ISourceHistoryWriter>();
        var variant = await ReadVariantAsync();

        var found = await writer.GetVariantIdentifiersAsync(variant.GameSlug, [variant.MarketHashName, "Test No Such Item (Field-Tested)"], CancellationToken.None);
        var otherGame = await writer.GetVariantIdentifiersAsync("no-such-game", [variant.MarketHashName], CancellationToken.None);
        var empty = await writer.GetVariantIdentifiersAsync(variant.GameSlug, [], CancellationToken.None);

        Assert.Equal(variant.Identifier, Assert.Single(found).Value);
        Assert.Equal(variant.MarketHashName, Assert.Single(found).Key);
        Assert.Empty(otherGame);
        Assert.Empty(empty);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddSourceHistoryWriter(fixture.SampleConfiguration));

    private static SourcePriceDaily Daily(int variantIdentifier, string sourceName, decimal price, int? volume, DateTime importedAtUtc) => new()
    {
        VariantIdentifier = variantIdentifier,
        SourceName = sourceName,
        PriceDate = Day,
        PriceKind = SourcePriceKind.MedianSale,
        PriceAmount = price,
        CurrencyCode = "USD",
        Volume = volume,
        ImportedAtUtc = importedAtUtc,
    };

    private static SourceSalesStatistic Statistic(
        int variantIdentifier, string sourceName, short windowDays, decimal? minimum, decimal? maximum, decimal? average, decimal? median, int volume, DateTime observedAtUtc) => new()
        {
            VariantIdentifier = variantIdentifier,
            SourceName = sourceName,
            WindowDays = windowDays,
            MinimumPrice = minimum,
            MaximumPrice = maximum,
            AveragePrice = average,
            MedianPrice = median,
            Volume = volume,
            CurrencyCode = "USD",
            ObservedAtUtc = observedAtUtc,
        };

    private async Task<(int Identifier, string MarketHashName, string GameSlug)> ReadVariantAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT variant.identifier, variant.market_hash_name, game.slug FROM item_variants AS variant "
            + "JOIN games AS game ON game.identifier = variant.game_identifier ORDER BY variant.identifier LIMIT 1",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return (reader.GetInt32(0), reader.GetString(1), reader.GetString(2));
    }

    private async Task<(decimal Price, string Currency, int? Volume, DateTime ImportedAt)> ReadDailyAsync(string sourceName)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT price_amount, currency_code, volume, imported_at_utc FROM source_price_daily WHERE source_name = @sourceName",
            connection);
        command.Parameters.AddWithValue("@sourceName", sourceName);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return (reader.GetDecimal(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetInt32(2), reader.GetDateTime(3));
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(statement, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task DeleteTestRowsAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        foreach (var statement in new[]
        {
            "DELETE FROM source_price_daily WHERE source_name LIKE 'Test%'",
            "DELETE FROM source_sales_statistics WHERE source_name LIKE 'Test%'",
        })
        {
            await using var command = new MySqlCommand(statement, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
