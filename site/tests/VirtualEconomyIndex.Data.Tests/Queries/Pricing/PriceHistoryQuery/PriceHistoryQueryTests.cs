using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.PriceHistoryQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PriceHistoryQueryTests : IClassFixture<PriceHistoryQueryDatabaseReset>
{
    private const string PinnedItemSlug = "ak-47-redline";
    private const string PinnedVariantSlug = "field-tested";
    private const int UnknownVariantIdentifier = 999_999_999;

    private readonly DatabaseFixture fixture;

    public PriceHistoryQueryTests(DatabaseFixture fixture, PriceHistoryQueryDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();

        Assert.NotNull(provider.GetRequiredService<IPriceHistoryQuery>());
    }

    [Fact]
    public async Task DailyReferenceHistoryOfThirtyDaysHasThirtyOnePointsInAscendingOrder()
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        var nowUtc = DatabaseFixture.SampleNowUtc;

        var history = await GetAsync(variantIdentifier, null, nowUtc.AddDays(-30), nowUtc, PriceHistoryGranularity.Daily);

        Assert.NotNull(history);
        Assert.Equal(variantIdentifier, history.VariantIdentifier);
        Assert.Null(history.MarketplaceIdentifier);
        Assert.Equal(PriceHistoryGranularity.Daily, history.Granularity);
        Assert.Equal(31, history.Points.Count);
        Assert.Equal(history.Points.Select(point => point.PeriodStartUtc).OrderBy(start => start), history.Points.Select(point => point.PeriodStartUtc));
        Assert.Equal(new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), history.Points[0].PeriodStartUtc);
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), history.Points[^1].PeriodStartUtc);
        Assert.All(history.Points, point => Assert.False(point.IsCarriedForward));
        var christmas = Assert.Single(history.Points, point => point.PeriodStartUtc.Date == new DateTime(2026, 12, 25));
        Assert.Equal(30.10m, christmas.Close);
    }

    [Fact]
    public async Task DaysOfImportedHistoryAreMarked()
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        await ExecuteAsync(
            "UPDATE reference_price_daily SET history_basis = 'Backcast' WHERE variant_identifier = @variantIdentifier AND price_date < '2026-12-20'",
            new MySqlParameter("@variantIdentifier", variantIdentifier));
        var nowUtc = DatabaseFixture.SampleNowUtc;

        var history = await GetAsync(variantIdentifier, null, nowUtc.AddDays(-30), nowUtc, PriceHistoryGranularity.Daily);

        Assert.All(history!.Points, point => Assert.Equal(point.PeriodStartUtc < new DateTime(2026, 12, 20), point.IsImported));
    }

    [Fact]
    public async Task HourlyReferenceHistoryShowsDeletedHoursCarriedForward()
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        var nowUtc = DatabaseFixture.SampleNowUtc;
        var firstDeleted = nowUtc.AddHours(-4);
        var secondDeleted = nowUtc.AddHours(-3);
        var before = await GetAsync(variantIdentifier, null, nowUtc.AddHours(-6), nowUtc, PriceHistoryGranularity.Hourly);
        Assert.NotNull(before);
        Assert.Equal(7, before.Points.Count);
        var closeBefore = before.Points.Single(point => point.PeriodStartUtc == nowUtc.AddHours(-5)).Close;

        await ExecuteAsync(
            "DELETE FROM reference_price_hourly WHERE variant_identifier = @variantIdentifier AND bucket_start_utc IN (@first, @second)",
            new MySqlParameter("@variantIdentifier", variantIdentifier),
            new MySqlParameter("@first", firstDeleted),
            new MySqlParameter("@second", secondDeleted));
        try
        {
            var history = await GetAsync(variantIdentifier, null, nowUtc.AddHours(-6), nowUtc, PriceHistoryGranularity.Hourly);

            Assert.NotNull(history);
            Assert.Equal(7, history.Points.Count);
            Assert.Equal(
                [false, false, true, true, false, false, false],
                history.Points.Select(point => point.IsCarriedForward).ToArray());
            Assert.All(
                history.Points.Where(point => point.IsCarriedForward),
                point =>
                {
                    Assert.Equal(closeBefore, point.Open);
                    Assert.Equal(closeBefore, point.High);
                    Assert.Equal(closeBefore, point.Low);
                    Assert.Equal(closeBefore, point.Close);
                });
            Assert.Equal(
                history.Points.Select(point => point.PeriodStartUtc).Order(),
                history.Points.Select(point => point.PeriodStartUtc));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task BucketsBeforeTheFirstKnownValueAreLeftOut()
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        var nowUtc = DatabaseFixture.SampleNowUtc;

        var history = await GetAsync(variantIdentifier, null, nowUtc.AddDays(-400), nowUtc.AddDays(-110), PriceHistoryGranularity.Daily);

        Assert.NotNull(history);
        Assert.Equal(10, history.Points.Count);
        Assert.Equal(nowUtc.Date.AddDays(-119), history.Points[0].PeriodStartUtc);
        Assert.All(history.Points, point => Assert.False(point.IsCarriedForward));
    }

    [Fact]
    public async Task MarketplaceHistoryOfSkinportReturnsPoints()
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        var marketplaceIdentifier = (short)await ScalarAsync("SELECT identifier FROM marketplaces WHERE slug = 'skinport'");
        var nowUtc = DatabaseFixture.SampleNowUtc;

        var daily = await GetAsync(variantIdentifier, marketplaceIdentifier, nowUtc.AddDays(-30), nowUtc, PriceHistoryGranularity.Daily);
        var hourly = await GetAsync(variantIdentifier, marketplaceIdentifier, nowUtc.AddHours(-6), nowUtc, PriceHistoryGranularity.Hourly);

        Assert.NotNull(daily);
        Assert.Equal(marketplaceIdentifier, daily.MarketplaceIdentifier);
        Assert.Equal(31, daily.Points.Count);
        Assert.All(daily.Points, point =>
        {
            Assert.True(point.Low <= point.High);
            Assert.Equal(12, point.Quantity);
        });
        Assert.NotNull(hourly);
        Assert.Equal(7, hourly.Points.Count);
        Assert.Equal(PriceHistoryGranularity.Hourly, hourly.Granularity);
        Assert.Equal(DateTimeKind.Utc, hourly.Points[0].PeriodStartUtc.Kind);
        Assert.Contains(hourly.Points, point => !point.IsCarriedForward);
        Assert.True(hourly.Points[^1].IsCarriedForward, "The sample has no hourly rollup for the current hour.");
    }

    [Fact]
    public async Task UnknownVariantIsNull()
    {
        var nowUtc = DatabaseFixture.SampleNowUtc;

        var history = await GetAsync(UnknownVariantIdentifier, null, nowUtc.AddDays(-30), nowUtc, PriceHistoryGranularity.Daily);

        Assert.Null(history);
    }

    [Fact]
    public async Task RangeMustStartBeforeItEnds()
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        var nowUtc = DatabaseFixture.SampleNowUtc;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => GetAsync(variantIdentifier, null, nowUtc, nowUtc, PriceHistoryGranularity.Daily));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => GetAsync(variantIdentifier, null, nowUtc, nowUtc.AddDays(-1), PriceHistoryGranularity.Hourly));
    }

    [Theory]
    [InlineData(false, PriceHistoryGranularity.Daily)]
    [InlineData(false, PriceHistoryGranularity.Hourly)]
    [InlineData(true, PriceHistoryGranularity.Daily)]
    [InlineData(true, PriceHistoryGranularity.Hourly)]
    public async Task RunsAtMostThreeStatementsAndNoneWhenCached(bool withMarketplace, PriceHistoryGranularity granularity)
    {
        var variantIdentifier = await FindPinnedVariantIdentifierAsync();
        short? marketplaceIdentifier = withMarketplace ? (short)await ScalarAsync("SELECT identifier FROM marketplaces WHERE slug = 'skinport'") : null;
        var nowUtc = DatabaseFixture.SampleNowUtc;
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IPriceHistoryQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(variantIdentifier, marketplaceIdentifier, nowUtc.AddHours(-6), nowUtc, granularity, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        var second = await query.GetAsync(variantIdentifier, marketplaceIdentifier, nowUtc.AddHours(-6), nowUtc, granularity, CancellationToken.None);

        Assert.NotNull(first);
        Assert.NotEmpty(first.Points);
        Assert.True(statementsOfFirstCall <= 3, $"The query ran {statementsOfFirstCall} statements.");
        Assert.NotNull(second);
        Assert.Equal(first.Points.Select(point => point.Close), second.Points.Select(point => point.Close));
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesThePrimaryKeyOfReferencePriceDaily()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM reference_price_daily WHERE variant_identifier = 1 AND price_date BETWEEN '2026-12-01' AND '2027-01-01'",
            "reference_price_daily",
            "PRIMARY");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddPriceHistoryQuery(fixture.SampleConfiguration));

    private async Task<PriceHistoryReadModel?> GetAsync(
        int variantIdentifier,
        short? marketplaceIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        PriceHistoryGranularity granularity)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IPriceHistoryQuery>()
            .GetAsync(variantIdentifier, marketplaceIdentifier, fromUtc, toUtc, granularity, CancellationToken.None);
    }

    private Task<int> FindPinnedVariantIdentifierAsync() =>
        ScalarAsync(
            """
            SELECT item_variants.identifier
            FROM item_variants
            INNER JOIN items ON items.identifier = item_variants.item_identifier
            WHERE items.slug = @itemSlug AND item_variants.slug = @variantSlug
            """,
            new MySqlParameter("@itemSlug", PinnedItemSlug),
            new MySqlParameter("@variantSlug", PinnedVariantSlug));

    private async Task<int> ScalarAsync(string commandText, params MySqlParameter[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class; values are parameters.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddRange(parameters);
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull
            ? throw new InvalidOperationException("The sample entity was not found.")
            : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private async Task ExecuteAsync(string commandText, params MySqlParameter[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class; values are parameters.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }
}
