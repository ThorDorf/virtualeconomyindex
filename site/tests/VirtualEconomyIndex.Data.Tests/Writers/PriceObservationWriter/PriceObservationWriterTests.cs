using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Data.Tests.ProviderVerification;
using VirtualEconomyIndex.Data.Writers;
using SharedFixture = VirtualEconomyIndex.Testing.MySqlContainerFixture;

namespace VirtualEconomyIndex.Data.Tests.Writers.PriceObservationWriter;

#pragma warning disable CA2100 // The statements are constants of this test class.
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PriceObservationWriterTests(SharedFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public async Task InitializeAsync()
    {
        await ExecuteAsync("DELETE FROM price_observations");
    }

    public async Task DisposeAsync()
    {
        await ExecuteAsync("DELETE FROM price_observations");
    }

    [Fact]
    public async Task One_thousand_rows_are_inserted_and_counted()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();

        var inserted = await writer.WriteAsync(CreateRows(1000), CancellationToken.None);

        Assert.Equal(1000, inserted);
        Assert.Equal(1000, await CountAsync());
    }

    [Fact]
    public async Task Writing_the_same_rows_again_inserts_nothing_and_leaves_the_rows()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();
        var rows = CreateRows(1000);
        await writer.WriteAsync(rows, CancellationToken.None);

        var inserted = await writer.WriteAsync(rows, CancellationToken.None);

        Assert.Equal(0, inserted);
        Assert.Equal(1000, await CountAsync());
    }

    [Fact]
    public async Task A_batch_with_ten_repeated_keys_inserts_990_rows()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();
        var rows = CreateRows(990).Concat(CreateRows(10)).ToList();

        var inserted = await writer.WriteAsync(rows, CancellationToken.None);

        Assert.Equal(1000, rows.Count);
        Assert.Equal(990, inserted);
        Assert.Equal(990, await CountAsync());
    }

    [Fact]
    public async Task A_duplicate_key_keeps_the_stored_values()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();
        await writer.WriteAsync([new PriceObservationRow(1, 2, ObservedAtUtc, 10.5m, 3)], CancellationToken.None);

        var inserted = await writer.WriteAsync([new PriceObservationRow(1, 2, ObservedAtUtc, 99m, 99)], CancellationToken.None);

        Assert.Equal(0, inserted);
        Assert.Equal(10.5m, await ScalarAsync<decimal>("SELECT price FROM price_observations"));
        Assert.Equal(3, await ScalarAsync<int>("SELECT quantity FROM price_observations"));
    }

    [Fact]
    public async Task A_delisting_row_is_stored_with_a_null_price()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();

        var inserted = await writer.WriteAsync([new PriceObservationRow(7, 3, ObservedAtUtc, null, 0)], CancellationToken.None);

        Assert.Equal(1, inserted);
        Assert.Equal(1, await ScalarAsync<long>("SELECT COUNT(*) FROM price_observations WHERE price IS NULL AND quantity = 0"));
    }

    [Fact]
    public async Task An_empty_collection_returns_zero_without_a_statement()
    {
        await using var provider = CreateProvider(out var logs);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();

        var inserted = await writer.WriteAsync([], CancellationToken.None);

        Assert.Equal(0, inserted);
        Assert.Empty(logs.Entries);
    }

    [Fact]
    public async Task Fifty_thousand_rows_are_written_in_under_ten_seconds()
    {
        // Slow by design: it proves the multi-row statements keep one poll of the launch volume (TECH-3, DATA-2)
        // well inside the 45 second step budget of the job runner; a statement per row would take minutes.
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();
        var rows = CreateRows(50000);

        var stopwatch = Stopwatch.StartNew();
        var inserted = await writer.WriteAsync(rows, CancellationToken.None);
        stopwatch.Stop();

        Assert.Equal(50000, inserted);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10), $"Took {stopwatch.Elapsed}.");
    }

    [Fact]
    public async Task No_statement_holds_more_rows_than_the_configured_count()
    {
        // The statement counter of the fixture only sees Entity Framework Core commands, so the writer's own
        // Debug log line (rows offered and statements executed) is the observable.
        await using var provider = CreateProvider(out var logs, rowsPerStatement: 100);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();

        var inserted = await writer.WriteAsync(CreateRows(250), CancellationToken.None);

        Assert.Equal(250, inserted);
        var entry = Assert.Single(logs.Entries, candidate => candidate.Level == LogLevel.Debug);
        Assert.Contains("250 rows offered", entry.Message, StringComparison.Ordinal);
        Assert.Contains("3 statements", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_local_time_row_throws_and_nothing_is_written()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();
        var rows = CreateRows(5).Append(new PriceObservationRow(99, 1, DateTime.SpecifyKind(ObservedAtUtc, DateTimeKind.Local), 1m, 1)).ToList();

        await Assert.ThrowsAsync<ArgumentException>(() => writer.WriteAsync(rows, CancellationToken.None));

        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task A_row_with_a_fraction_of_a_second_throws_and_nothing_is_written()
    {
        await using var provider = CreateProvider(out _);
        var writer = provider.GetRequiredService<IPriceObservationWriter>();
        var rows = CreateRows(5).Append(new PriceObservationRow(99, 1, ObservedAtUtc.AddMilliseconds(500), 1m, 1)).ToList();

        await Assert.ThrowsAsync<ArgumentException>(() => writer.WriteAsync(rows, CancellationToken.None));

        Assert.Equal(0, await CountAsync());
    }

    private static List<PriceObservationRow> CreateRows(int count)
    {
        return Enumerable.Range(1, count)
            .Select(position => new PriceObservationRow(position, 1, ObservedAtUtc, position + 0.25m, position))
            .ToList();
    }

    private ServiceProvider CreateProvider(out CapturingLoggerProvider logs, int? rowsPerStatement = null)
    {
        var capture = new CapturingLoggerProvider();
        logs = capture;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(rowsPerStatement is null
                ? []
                : [KeyValuePair.Create<string, string?>("Data:BulkInsertRowsPerStatement", rowsPerStatement.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))])
            .Build();
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(capture));
        services.AddSingleton(_ => new MySqlDataSourceBuilder(fixture.ConnectionString).Build());
        services.AddPriceObservationWriter(configuration);
        return services.BuildServiceProvider();
    }

    private async Task ExecuteAsync(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(commandText, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> CountAsync()
    {
        return await ScalarAsync<long>("SELECT COUNT(*) FROM price_observations");
    }

    private async Task<T> ScalarAsync<T>(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(commandText, connection);
        return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }
}
