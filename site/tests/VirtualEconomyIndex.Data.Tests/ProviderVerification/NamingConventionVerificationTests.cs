using Microsoft.EntityFrameworkCore;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Verification (c): the <c>snake_case</c> convention and the type defaults reach <c>information_schema</c>.</summary>
[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class NamingConventionVerificationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task Columns_are_snake_case_with_the_expected_types()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<NamingVerificationDbContext>().UseMySQL(connectionString).Options;
        await using (var context = new NamingVerificationDbContext(options))
        {
            Assert.True(await context.Database.EnsureCreatedAsync());
        }

        var columns = await DatabaseQueries.ReadColumnsAsync(connectionString, NamingVerificationDbContext.ExplicitTableName);

        Assert.Equal(
            ["ExplicitColumn", "highest_buy_order_price", "identifier", "is_stat_trak", "lowest_price", "market_hash_name", "marketplace_identifier", "observed_at_utc", "sales_count_last_24_hours"],
            columns.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("bigint", columns["identifier"].ColumnType);
        Assert.Equal("varchar(200)", columns["market_hash_name"].ColumnType);
        Assert.Equal("utf8mb4", columns["market_hash_name"].CharacterSet);
        Assert.Equal("decimal(18,4)", columns["lowest_price"].ColumnType);
        Assert.Equal("decimal(18,4)", columns["highest_buy_order_price"].ColumnType);
        Assert.Equal("int", columns["sales_count_last_24_hours"].ColumnType);
        Assert.Equal("smallint", columns["marketplace_identifier"].ColumnType);
        Assert.Equal("tinyint(1)", columns["is_stat_trak"].ColumnType);
        Assert.Equal("datetime", columns["observed_at_utc"].ColumnType);
    }

    [Fact]
    public async Task Rows_round_trip_through_the_snake_case_columns()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<NamingVerificationDbContext>().UseMySQL(connectionString).Options;
        var observedAtUtc = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
        await using (var context = new NamingVerificationDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();
            context.Set<NamingProbeRecord>().Add(new NamingProbeRecord
            {
                Identifier = 1,
                MarketHashName = "AK-47 | Redline (Field-Tested) ★ ™",
                LowestPrice = 31.2345m,
                HighestBuyOrderPrice = null,
                SalesCountLast24Hours = 12,
                MarketplaceIdentifier = 3,
                IsStatTrak = true,
                ObservedAtUtc = observedAtUtc,
                ExplicitlyNamed = "explicit",
            });
            await context.SaveChangesAsync();
        }

        await using var readContext = new NamingVerificationDbContext(options);
        var record = await readContext.Set<NamingProbeRecord>().SingleAsync(probe => probe.SalesCountLast24Hours == 12);

        Assert.Equal("AK-47 | Redline (Field-Tested) ★ ™", record.MarketHashName);
        Assert.Equal(31.2345m, record.LowestPrice);
        Assert.Null(record.HighestBuyOrderPrice);
        Assert.True(record.IsStatTrak);
        Assert.Equal(observedAtUtc, DateTime.SpecifyKind(record.ObservedAtUtc, DateTimeKind.Utc));
    }
}
