using System.Diagnostics;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Writing;

/// <summary>
/// The writer against the sample database. Each test creates its own marketplace and variants, so the tests share no
/// summary rows; the class loads the sample data again when it has finished.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ObservationChangeWriterTests : IClassFixture<ObservationChangeWriterDatabaseReset>, IAsyncLifetime, IDisposable
{
    private const int VariantCount = 30;
    private const decimal ReferencePriceOfFirstVariant = 10m;
    private static readonly DateTime FirstPollUtc = DatabaseFixture.SampleNowUtc.AddHours(1);
    private static readonly DateTime SecondPollUtc = FirstPollUtc.AddMinutes(5);

    private readonly DatabaseFixture fixture;
    private readonly CapturingLoggerProvider logs = new();
    private readonly string suffix = Guid.NewGuid().ToString("N")[..12];
    private ServiceProvider provider = null!;
    private short marketplaceIdentifier;
    private int[] variantIdentifiers = [];

    public ObservationChangeWriterTests(DatabaseFixture fixture, ObservationChangeWriterDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        provider = fixture.CreateServiceProvider(services =>
        {
            services.AddLogging(builder => builder.AddProvider(logs).SetMinimumLevel(LogLevel.Information));
            services.AddPriceObservationWriter(fixture.SampleConfiguration);
            services.AddMarketplaceListingSummaryWriter(fixture.SampleConfiguration);
            services.AddObservationChangeWriter(fixture.SampleConfiguration);
        });

        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var marketplace = new Marketplace
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            ConnectorName = "ChangeWriter" + suffix,
            Slug = "change-writer-" + suffix,
            Name = "Change writer " + suffix,
            WebsiteUrl = "https://example.test/",
            MarketplaceType = MarketplaceType.PeerToPeer,
            QuoteCurrencyIdentifier = 1,
            PermissionStatus = PermissionStatus.NotAsked,
        };
        var item = new Item
        {
            GameIdentifier = 1,
            ItemClassIdentifier = 1,
            SourceKey = "change-writer-" + suffix,
            Name = "Change writer item " + suffix,
            Slug = "change-writer-item-" + suffix,
            Status = ItemStatus.Active,
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            UpdatedAtUtc = DatabaseFixture.SampleNowUtc,
        };
        for (var index = 0; index < VariantCount; index++)
        {
            item.Variants.Add(new ItemVariant
            {
                GameIdentifier = 1,
                MarketHashName = Name(index),
                Slug = "variant-" + index.ToString(CultureInfo.InvariantCulture),
                Label = "Variant " + index.ToString(CultureInfo.InvariantCulture),
                SortOrder = (short)index,
                Status = ItemStatus.Active,
                CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            });
        }

        context.Add(marketplace);
        context.Add(item);
        await context.SaveChangesAsync();
        marketplaceIdentifier = marketplace.Identifier;
        variantIdentifiers = item.Variants.OrderBy(variant => variant.SortOrder).Select(variant => variant.Identifier).ToArray();

        // Only the first variant has a reference price; the others accept every price.
        context.Add(new ReferencePrice
        {
            VariantIdentifier = variantIdentifiers[0],
            Price = ReferencePriceOfFirstVariant,
            MarketplaceCount = 2,
            PriceChangedAtUtc = DatabaseFixture.SampleNowUtc,
            CalculatedAtUtc = DatabaseFixture.SampleNowUtc,
        });
        await context.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await provider.DisposeAsync();
    }

    public void Dispose()
    {
        logs.Dispose();
    }

    [Fact]
    public async Task FirstPollWritesEveryRow()
    {
        var result = await WriteAsync(Batch(FirstPollUtc, Enumerable.Range(0, 5).Select(index => Observation(index, 5m + index, 2, FirstPollUtc))));

        Assert.Equal(new PollWriteResult(5, 5, 0, 0, 0), result);
        Assert.Equal(5, await CountObservationsAsync());
        var summary = await ReadSummaryAsync(variantIdentifiers[3]);
        Assert.Equal(8m, summary.LowestPrice);
        Assert.Equal(FirstPollUtc, summary.LastChangedAtUtc);
        Assert.Equal(FirstPollUtc, summary.LastSeenAtUtc);
    }

    [Fact]
    public async Task IdenticalSecondPollAddsNoObservationAndMovesLastSeen()
    {
        await WriteAsync(Batch(FirstPollUtc, Enumerable.Range(0, 5).Select(index => Observation(index, 5m + index, 2, FirstPollUtc))));

        var result = await WriteAsync(Batch(SecondPollUtc, Enumerable.Range(0, 5).Select(index => Observation(index, 5m + index, 2, SecondPollUtc))));

        Assert.Equal(new PollWriteResult(5, 0, 0, 0, 0), result);
        Assert.Equal(5, await CountObservationsAsync());
        var summary = await ReadSummaryAsync(variantIdentifiers[2]);
        Assert.Equal(FirstPollUtc, summary.LastChangedAtUtc);
        Assert.Equal(SecondPollUtc, summary.LastSeenAtUtc);
    }

    [Fact]
    public async Task ChangedQuantityWritesOneRow()
    {
        await WriteAsync(Batch(FirstPollUtc, Enumerable.Range(0, 3).Select(index => Observation(index, 5m, 2, FirstPollUtc))));

        var result = await WriteAsync(Batch(SecondPollUtc, Enumerable.Range(0, 3).Select(index => Observation(index, 5m, index == 1 ? 7 : 2, SecondPollUtc))));

        Assert.Equal(1, result.Changed);
        Assert.Equal(4, await CountObservationsAsync());
        var summary = await ReadSummaryAsync(variantIdentifiers[1]);
        Assert.Equal(7, summary.Quantity);
        Assert.Equal(SecondPollUtc, summary.LastChangedAtUtc);
    }

    [Fact]
    public async Task CompleteSnapshotWritesOneDelistingRow()
    {
        await WriteAsync(Batch(FirstPollUtc, Enumerable.Range(1, 3).Select(index => Observation(index, 5m, 2, FirstPollUtc)), isCompleteSnapshot: true));

        var result = await WriteAsync(Batch(SecondPollUtc, [Observation(1, 5m, 2, SecondPollUtc), Observation(2, 5m, 2, SecondPollUtc)], isCompleteSnapshot: true));
        var repeated = await WriteAsync(Batch(SecondPollUtc, [Observation(1, 5m, 2, SecondPollUtc), Observation(2, 5m, 2, SecondPollUtc)], isCompleteSnapshot: true));

        Assert.Equal(1, result.Delisted);
        Assert.Equal(0, repeated.Delisted);
        var delisting = await ReadObservationAsync(variantIdentifiers[3], SecondPollUtc);
        Assert.Null(delisting.Price);
        Assert.Equal(0, delisting.Quantity);
        var summary = await ReadSummaryAsync(variantIdentifiers[3]);
        Assert.Null(summary.LowestPrice);
        Assert.Equal(0, summary.Quantity);
        Assert.Equal(SecondPollUtc, summary.LastChangedAtUtc);
        Assert.Equal(4, await CountObservationsAsync());
    }

    [Fact]
    public async Task EuroPriceIsConvertedWithTheNewestRate()
    {
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            var euro = await context.Set<Currency>().SingleAsync(currency => currency.Code == "EUR");
            context.Add(new ExchangeRate
            {
                CurrencyIdentifier = euro.Identifier,
                // Newer than every rate of the sample data, which ends on the anchor day.
                RateDate = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(1),
                UnitsPerUnitedStatesDollar = 0.8m,
                SourceName = "EuropeanCentralBank",
                ImportedAtUtc = DatabaseFixture.SampleNowUtc,
            });
            await context.SaveChangesAsync();
        }

        var result = await WriteAsync(Batch(FirstPollUtc, [Observation(4, 8m, 1, FirstPollUtc, currencyCode: "EUR"), Observation(5, 8m, 1, FirstPollUtc, currencyCode: "XTS")]));

        Assert.Equal(new PollWriteResult(2, 1, 0, 1, 0), result);
        Assert.Equal(10m, (await ReadObservationAsync(variantIdentifiers[4], FirstPollUtc)).Price);
        Assert.Equal(10m, (await ReadSummaryAsync(variantIdentifiers[4])).LowestPrice);
    }

    /// <summary>With a subquery per row this read took over four minutes, and no job ran in the meantime.</summary>
    [Fact]
    public async Task The_newest_rates_are_read_quickly_from_the_full_history_of_the_central_bank()
    {
        await ExecuteAsync(
            "SET SESSION cte_max_recursion_depth = 10000; "
                + "INSERT IGNORE INTO exchange_rates (currency_identifier, rate_date, units_per_united_states_dollar, source_name, imported_at_utc) "
                + "WITH RECURSIVE days AS (SELECT 1 AS day_number UNION ALL SELECT day_number + 1 FROM days WHERE day_number < 7000) "
                + "SELECT currencies.identifier, DATE_SUB(@newestDay, INTERVAL days.day_number DAY), 5, 'Test', @newestDay FROM currencies CROSS JOIN days",
            command => command.Parameters.AddWithValue("@newestDay", DatabaseFixture.SampleNowUtc.Date.AddYears(-1)));

        var stopwatch = Stopwatch.StartNew();
        await WriteAsync(Batch(FirstPollUtc, [Observation(2, 9m, 3, FirstPollUtc, "EUR")]));

        Assert.InRange(stopwatch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(10));
        Assert.NotEqual(1.8m, (await ReadObservationAsync(variantIdentifiers[2], FirstPollUtc)).Price);
    }

    [Fact]
    public async Task RepeatedStepAfterLostSummaryIgnoresTheDuplicateKey()
    {
        var batch = Batch(FirstPollUtc, [Observation(6, 5m, 2, FirstPollUtc)]);
        await WriteAsync(batch);
        await ExecuteAsync(
            "DELETE FROM marketplace_listing_summaries WHERE marketplace_identifier = @marketplace",
            command => command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier));

        var result = await WriteAsync(batch);

        Assert.Equal(1, result.Changed);
        Assert.Equal(1, await CountObservationsAsync());
        Assert.Equal(5m, (await ReadSummaryAsync(variantIdentifiers[6])).LowestPrice);
    }

    [Fact]
    public async Task PriceElevenTimesTheReferencePriceIsRejectedAndTheSummaryIsUnchanged()
    {
        await WriteAsync(Batch(FirstPollUtc, [Observation(0, 10m, 2, FirstPollUtc)]));
        var before = await ReadSummaryAsync(variantIdentifiers[0]);

        var result = await WriteAsync(Batch(SecondPollUtc, [Observation(0, ReferencePriceOfFirstVariant * 11, 2, SecondPollUtc)]));

        Assert.Equal(new PollWriteResult(1, 0, 1, 0, 0), result);
        Assert.Equal(before, await ReadSummaryAsync(variantIdentifiers[0]));
        Assert.Equal(1, await CountObservationsAsync());
        var warning = Assert.Single(logs.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains(Name(0), StringComparison.Ordinal));
        Assert.Contains("110", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AReferencePriceOfOneMarketplaceRejectsNothing()
    {
        await ExecuteAsync(
            "UPDATE reference_prices SET marketplace_count = 1 WHERE variant_identifier = @variant",
            command => command.Parameters.AddWithValue("@variant", variantIdentifiers[0]));

        var result = await WriteAsync(Batch(FirstPollUtc, [Observation(0, ReferencePriceOfFirstVariant / 11, 2, FirstPollUtc)]));

        Assert.Equal(0, result.Rejected);
        Assert.Equal(1, result.Changed);
    }

    [Fact]
    public async Task OnlyTheFirstTwentyRejectionsAreLogged()
    {
        await ExecuteAsync(
            "INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc) "
            + "SELECT identifier, 1, 2, 0, 0, @now, @now FROM item_variants WHERE identifier IN (" + string.Join(", ", variantIdentifiers.Skip(1)) + ")",
            command => command.Parameters.AddWithValue("@now", DatabaseFixture.SampleNowUtc));

        var result = await WriteAsync(Batch(FirstPollUtc, Enumerable.Range(1, 25).Select(index => Observation(index, 100m, 1, FirstPollUtc))));

        Assert.Equal(25, result.Rejected);
        Assert.Equal(20, logs.Entries.Count(entry => entry.Level == LogLevel.Warning && entry.Category.EndsWith(nameof(ObservationChangeWriter), StringComparison.Ordinal)));
        Assert.Equal(0, await CountObservationsAsync());
    }

    private string Name(int index) => "Change writer variant " + suffix + " " + index.ToString(CultureInfo.InvariantCulture);

    private MatchedObservation Observation(int index, decimal? price, int? quantity, DateTime observedAtUtc, string currencyCode = "USD") =>
        new(variantIdentifiers[index], new MarketplaceObservation(Name(index), null, price, currencyCode, quantity, null, null, null, null, observedAtUtc, null));

    private PollBatch Batch(DateTime pollStartedAtUtc, IEnumerable<MatchedObservation> observations, bool isCompleteSnapshot = false) =>
        new(marketplaceIdentifier, 1, "ChangeWriter" + suffix, observations.ToList(), isCompleteSnapshot, pollStartedAtUtc);

    private async Task<PollWriteResult> WriteAsync(PollBatch batch)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IObservationChangeWriter>().WriteAsync(batch, CancellationToken.None);
    }

    private async Task<int> CountObservationsAsync()
    {
        await using var connection = await provider.GetRequiredService<MySqlDataSource>().OpenConnectionAsync();
        await using var command = new MySqlCommand("SELECT COUNT(*) FROM price_observations WHERE marketplace_identifier = @marketplace", connection);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task<(decimal? Price, int? Quantity)> ReadObservationAsync(int variantIdentifier, DateTime observedAtUtc)
    {
        await using var connection = await provider.GetRequiredService<MySqlDataSource>().OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT price, quantity FROM price_observations WHERE marketplace_identifier = @marketplace AND variant_identifier = @variant AND observed_at_utc = @observed",
            connection);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        command.Parameters.AddWithValue("@variant", variantIdentifier);
        command.Parameters.AddWithValue("@observed", observedAtUtc);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The observation was not written.");
        return (reader.IsDBNull(0) ? null : reader.GetDecimal(0), reader.IsDBNull(1) ? null : reader.GetInt32(1));
    }

    private async Task<StoredSummary> ReadSummaryAsync(int variantIdentifier)
    {
        await using var connection = await provider.GetRequiredService<MySqlDataSource>().OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT lowest_price, quantity, last_changed_at_utc, last_seen_at_utc FROM marketplace_listing_summaries "
            + "WHERE marketplace_identifier = @marketplace AND variant_identifier = @variant",
            connection);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        command.Parameters.AddWithValue("@variant", variantIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The summary was not written.");
        return new StoredSummary(
            reader.IsDBNull(0) ? null : reader.GetDecimal(0),
            reader.IsDBNull(1) ? null : reader.GetInt32(1),
            DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc),
            DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc));
    }

    private async Task ExecuteAsync(string commandText, Action<MySqlCommand> addParameters)
    {
        await using var connection = await provider.GetRequiredService<MySqlDataSource>().OpenConnectionAsync();
#pragma warning disable CA2100 // Test statements: fixed text and identifiers created by the test itself.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        addParameters(command);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record StoredSummary(decimal? LowestPrice, int? Quantity, DateTime LastChangedAtUtc, DateTime LastSeenAtUtc);
}

/// <summary>Loads the sample data again when <see cref="ObservationChangeWriterTests"/> has finished, because its tests write rows.</summary>
public sealed class ObservationChangeWriterDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
