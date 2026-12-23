using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.MarketplaceListingSummaryWriter;

[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceListingSummaryWriterTests : IAsyncLifetime
{
    private static readonly DateTime FirstSeen = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SecondSeen = new(2027, 1, 1, 12, 5, 0, DateTimeKind.Utc);

    private readonly MySqlContainerFixture fixture;
    private readonly List<(LogLevel Level, IReadOnlyDictionary<string, object?> Values)> logEntries = [];
    private readonly string suffix = Guid.NewGuid().ToString("N")[..12];
    private ServiceProvider provider = null!;
    private MySqlDataSource dataSource = null!;
    private short marketplaceIdentifier;
    private short otherMarketplaceIdentifier;
    private int[] variantIdentifiers = [];

    public MarketplaceListingSummaryWriterTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        dataSource = new MySqlDataSourceBuilder(fixture.ConnectionString).Build();
        var services = new ServiceCollection();
        services.AddSingleton(dataSource);
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(FirstSeen));
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(new StatementLogCapture(logEntries)));
        services.AddMarketplaceListingSummaryWriter(new ConfigurationBuilder().Build());
        provider = services.BuildServiceProvider();

        await using var context = fixture.CreateContext();
        var marketplace = CreateMarketplace("one");
        var otherMarketplace = CreateMarketplace("two");
        var item = new Item
        {
            GameIdentifier = 1,
            ItemClassIdentifier = 1,
            SourceKey = "writer-" + suffix,
            Name = "Writer test item " + suffix,
            Slug = "writer-test-" + suffix,
            Status = ItemStatus.Active,
            CreatedAtUtc = FirstSeen,
            UpdatedAtUtc = FirstSeen,
        };
        for (var index = 0; index < 2600; index++)
        {
            item.Variants.Add(new ItemVariant
            {
                GameIdentifier = 1,
                Slug = "variant-" + index.ToString(CultureInfo.InvariantCulture),
                Label = "Variant " + index.ToString(CultureInfo.InvariantCulture),
                SortOrder = (short)(index % 30000),
                Status = ItemStatus.Active,
                CreatedAtUtc = FirstSeen,
            });
        }

        context.Add(marketplace);
        context.Add(otherMarketplace);
        context.Add(item);
        await context.SaveChangesAsync();
        marketplaceIdentifier = marketplace.Identifier;
        otherMarketplaceIdentifier = otherMarketplace.Identifier;
        variantIdentifiers = item.Variants.OrderBy(variant => variant.SortOrder).Select(variant => variant.Identifier).ToArray();
    }

    public async Task DisposeAsync()
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "DELETE FROM marketplace_listing_summaries WHERE marketplace_identifier IN ({0}, {1})", marketplaceIdentifier, otherMarketplaceIdentifier);
        await context.Database.ExecuteSqlRawAsync(
            "DELETE v FROM item_variants v JOIN items i ON i.identifier = v.item_identifier WHERE i.slug = {0}", "writer-test-" + suffix);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM items WHERE slug = {0}", "writer-test-" + suffix);
        await context.Database.ExecuteSqlRawAsync(
            "DELETE FROM marketplaces WHERE identifier IN ({0}, {1})", marketplaceIdentifier, otherMarketplaceIdentifier);
        await provider.DisposeAsync();
        await dataSource.DisposeAsync();
    }

    [Fact]
    public async Task FirstUpsertInsertsWithBothTimesEqual()
    {
        var writer = CreateWriter();

        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 31.20m, 12, changed: true)], FirstSeen, CancellationToken.None);

        var stored = await ReadAsync(variantIdentifiers[0]);
        Assert.Equal(31.2m, stored.LowestPrice);
        Assert.Equal(12, stored.Quantity);
        Assert.Equal(30.0m, stored.MedianPrice);
        Assert.Equal(29.5m, stored.HighestBuyOrderPrice);
        Assert.Equal(7, stored.SalesCount);
        Assert.Equal("https://example.test/listing/0", stored.ListingUrl);
        Assert.Equal(FirstSeen, stored.LastChangedAtUtc);
        Assert.Equal(FirstSeen, stored.LastSeenAtUtc);
    }

    [Fact]
    public async Task UnchangedSecondUpsertMovesOnlyLastSeen()
    {
        var writer = CreateWriter();
        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 31.20m, 12, changed: true)], FirstSeen, CancellationToken.None);

        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 99.99m, 99, changed: false)], SecondSeen, CancellationToken.None);

        var stored = await ReadAsync(variantIdentifiers[0]);
        Assert.Equal(31.2m, stored.LowestPrice);
        Assert.Equal(12, stored.Quantity);
        Assert.Equal(FirstSeen, stored.LastChangedAtUtc);
        Assert.Equal(SecondSeen, stored.LastSeenAtUtc);
    }

    [Fact]
    public async Task ChangedRowMovesBothTimesAndThePrice()
    {
        var writer = CreateWriter();
        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 31.20m, 12, changed: true)], FirstSeen, CancellationToken.None);

        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 30.10m, 9, changed: true)], SecondSeen, CancellationToken.None);

        var stored = await ReadAsync(variantIdentifiers[0]);
        Assert.Equal(30.1m, stored.LowestPrice);
        Assert.Equal(9, stored.Quantity);
        Assert.Equal(SecondSeen, stored.LastChangedAtUtc);
        Assert.Equal(SecondSeen, stored.LastSeenAtUtc);
    }

    [Fact]
    public async Task TheReportAndTheBuyOrderAreRenewedAlsoWhenThePriceStays()
    {
        var writer = CreateWriter();
        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 31.20m, 12, changed: true) with { ReportedAtUtc = FirstSeen.AddHours(-3) }], FirstSeen, CancellationToken.None);

        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 31.20m, 12, changed: false) with { ReportedAtUtc = SecondSeen.AddHours(-1), HighestBuyOrderPrice = 25m }], SecondSeen, CancellationToken.None);

        await using var context = fixture.CreateContext();
        var stored = await context.Set<MarketplaceListingSummary>().AsNoTracking().SingleAsync(row => row.VariantIdentifier == variantIdentifiers[0] && row.MarketplaceIdentifier == marketplaceIdentifier);
        Assert.Equal((SecondSeen.AddHours(-1), 25m, FirstSeen), (stored.ReportedAtUtc, stored.HighestBuyOrderPrice, stored.LastChangedAtUtc));
    }

    [Fact]
    public async Task ChangedAndUnchangedRowsShareOneStatement()
    {
        var writer = CreateWriter();
        await writer.UpsertAsync(
            marketplaceIdentifier, [Row(0, 10m, 1, changed: true), Row(1, 20m, 2, changed: true)], FirstSeen, CancellationToken.None);
        logEntries.Clear();

        await writer.UpsertAsync(
            marketplaceIdentifier, [Row(0, 11m, 5, changed: true), Row(1, 99m, 9, changed: false)], SecondSeen, CancellationToken.None);

        Assert.Equal(1, StatementCount());
        var changed = await ReadAsync(variantIdentifiers[0]);
        var unchanged = await ReadAsync(variantIdentifiers[1]);
        Assert.Equal(11m, changed.LowestPrice);
        Assert.Equal(SecondSeen, changed.LastChangedAtUtc);
        Assert.Equal(20m, unchanged.LowestPrice);
        Assert.Equal(FirstSeen, unchanged.LastChangedAtUtc);
        Assert.Equal(SecondSeen, unchanged.LastSeenAtUtc);
    }

    [Fact]
    public async Task TwoThousandFiveHundredRowsAreWrittenInThreeStatements()
    {
        var writer = CreateWriter();
        var rows = Enumerable.Range(0, 2500).Select(index => Row(index, 1m + index, index, changed: true)).ToArray();
        logEntries.Clear();

        var written = await writer.UpsertAsync(marketplaceIdentifier, rows, FirstSeen, CancellationToken.None);

        Assert.Equal(2500, written);
        Assert.Equal(3, StatementCount());
        Assert.Equal(2500, (await writer.GetCurrentStatesAsync(marketplaceIdentifier, 1, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task GetCurrentStatesReturnsOnlyTheGivenMarketplace()
    {
        var writer = CreateWriter();
        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 5m, 3, changed: true)], FirstSeen, CancellationToken.None);
        await writer.UpsertAsync(otherMarketplaceIdentifier, [Row(1, 6m, 4, changed: true)], FirstSeen, CancellationToken.None);

        var states = await writer.GetCurrentStatesAsync(marketplaceIdentifier, 1, CancellationToken.None);

        var entry = Assert.Single(states);
        Assert.Equal(variantIdentifiers[0], entry.Key);
        Assert.Equal(new ListingSummaryState(5m, 3), entry.Value);

        // Another game at the same marketplace has none, so its complete snapshot delists nothing of this game.
        Assert.Empty(await writer.GetCurrentStatesAsync(marketplaceIdentifier, 30, CancellationToken.None));
    }

    [Fact]
    public async Task DelistingIsStored()
    {
        var writer = CreateWriter();
        await writer.UpsertAsync(marketplaceIdentifier, [Row(0, 5m, 3, changed: true)], FirstSeen, CancellationToken.None);
        var delisting = new ListingSummaryRow(variantIdentifiers[0], null, 0, null, null, null, null, true);

        await writer.UpsertAsync(marketplaceIdentifier, [delisting], SecondSeen, CancellationToken.None);

        var states = await writer.GetCurrentStatesAsync(marketplaceIdentifier, 1, CancellationToken.None);
        Assert.Equal(new ListingSummaryState(null, 0), states[variantIdentifiers[0]]);
        var stored = await ReadAsync(variantIdentifiers[0]);
        Assert.Null(stored.ListingUrl);
        Assert.Equal(SecondSeen, stored.LastChangedAtUtc);
    }

    [Fact]
    public async Task EmptyInputRunsNoStatement()
    {
        var writer = CreateWriter();
        logEntries.Clear();

        var written = await writer.UpsertAsync(marketplaceIdentifier, [], FirstSeen, CancellationToken.None);

        Assert.Equal(0, written);
        Assert.Empty(logEntries);
    }

    private Marketplace CreateMarketplace(string name)
    {
        return new Marketplace
        {
            CreatedAtUtc = FirstSeen,
            ConnectorName = "WriterTest" + name + suffix,
            Slug = "writer-test-" + name + "-" + suffix,
            Name = "Writer test " + name,
            WebsiteUrl = "https://example.test/",
            MarketplaceType = MarketplaceType.PeerToPeer,
            QuoteCurrencyIdentifier = 1,
            PermissionStatus = PermissionStatus.NotAsked,
        };
    }

    private IMarketplaceListingSummaryWriter CreateWriter()
    {
        return provider.CreateScope().ServiceProvider.GetRequiredService<IMarketplaceListingSummaryWriter>();
    }

    private ListingSummaryRow Row(int variantIndex, decimal price, int quantity, bool changed)
    {
        return new ListingSummaryRow(
            variantIdentifiers[variantIndex],
            price,
            quantity,
            30.0m,
            29.5m,
            7,
            "https://example.test/listing/" + variantIndex.ToString(CultureInfo.InvariantCulture),
            changed);
    }

    private int StatementCount()
    {
        var entry = Assert.Single(logEntries);
        Assert.Equal(LogLevel.Debug, entry.Level);
        return Convert.ToInt32(entry.Values["StatementCount"], CultureInfo.InvariantCulture);
    }

    private async Task<StoredRow> ReadAsync(int variantIdentifier)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT lowest_price, quantity, median_price, highest_buy_order_price, sales_count_last_24_hours, listing_url, last_changed_at_utc, last_seen_at_utc "
            + "FROM marketplace_listing_summaries WHERE variant_identifier = @variant AND marketplace_identifier = @marketplace";
        command.Parameters.AddWithValue("@variant", variantIdentifier);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return new StoredRow(
            reader.IsDBNull(0) ? null : reader.GetDecimal(0),
            reader.IsDBNull(1) ? null : reader.GetInt32(1),
            reader.IsDBNull(2) ? null : reader.GetDecimal(2),
            reader.IsDBNull(3) ? null : reader.GetDecimal(3),
            reader.IsDBNull(4) ? null : reader.GetInt32(4),
            reader.IsDBNull(5) ? null : reader.GetString(5),
            DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc),
            DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc));
    }

    private sealed record StoredRow(
        decimal? LowestPrice,
        int? Quantity,
        decimal? MedianPrice,
        decimal? HighestBuyOrderPrice,
        int? SalesCount,
        string? ListingUrl,
        DateTime LastChangedAtUtc,
        DateTime LastSeenAtUtc);
}
