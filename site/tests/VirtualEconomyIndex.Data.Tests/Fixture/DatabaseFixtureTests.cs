using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Fixture;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DatabaseFixtureTests
{
    private readonly DatabaseFixture fixture;

    public DatabaseFixtureTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task FortyItemsExist()
    {
        var count = await ScalarAsync("SELECT COUNT(*) FROM items");

        Assert.Equal(40L, count);
    }

    [Fact]
    public async Task PinnedReferencePriceIsThirtyOneSixtyFive()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlConnector.MySqlCommand(
            """
            SELECT reference_prices.price
            FROM reference_prices
            INNER JOIN item_variants ON item_variants.identifier = reference_prices.variant_identifier
            INNER JOIN items ON items.identifier = item_variants.item_identifier
            WHERE items.slug = 'ak-47-redline' AND item_variants.slug = 'field-tested'
            """,
            connection);

        var price = (decimal)(await command.ExecuteScalarAsync() ?? throw new InvalidOperationException("No reference price."));

        Assert.Equal(31.65m, price);
    }

    [Fact]
    public void TimeProviderIsTheSampleTime()
    {
        Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), fixture.TimeProvider.GetUtcNow().UtcDateTime);
        Assert.Equal(DatabaseFixture.SampleNowUtc, fixture.TimeProvider.GetUtcNow().UtcDateTime);
    }

    [Fact]
    public async Task ServiceProviderResolvesTheContextAndSharedServices()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var itemCount = await context.Database.SqlQuery<long>($"SELECT COUNT(*) AS Value FROM items").SingleAsync();

        Assert.Equal(40L, itemCount);
        Assert.NotNull(provider.GetRequiredService<MySqlConnector.MySqlDataSource>());
        Assert.Same(fixture.TimeProvider, provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public void SampleConfigurationHoldsPlanLimits()
    {
        Assert.Equal("50", fixture.SampleConfiguration["Plans:Free:MaximumAlerts"]);
        Assert.Equal("2", fixture.SampleConfiguration["Marketplaces:Waxpeer:Fees:BuyerFeePercent"]);
        Assert.Equal("SteamExact", fixture.SampleConfiguration["Marketplaces:SteamCommunityMarket:Fees:FeeModel"]);
        Assert.Equal("5000", fixture.SampleConfiguration["Api:Tiers:Pro:RequestsPerDay"]);
        Assert.Equal(fixture.ConnectionString, fixture.SampleConfiguration["ConnectionStrings:VirtualEconomyIndex"]);
    }

    [Fact]
    public async Task ResetRestoresTheItemsAfterTheyWereDeleted()
    {
        try
        {
            await Execute("SET FOREIGN_KEY_CHECKS = 0", "DELETE FROM items", "SET FOREIGN_KEY_CHECKS = 1");
            Assert.Equal(0L, await ScalarAsync("SELECT COUNT(*) FROM items"));

            await fixture.ResetAsync();

            Assert.Equal(40L, await ScalarAsync("SELECT COUNT(*) FROM items"));
            Assert.Equal(1L, await ScalarAsync("SELECT COUNT(*) FROM games WHERE is_released = 1"));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Constant statements of this test class.
        await using var command = new MySqlConnector.MySqlCommand(sql, connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task Execute(params string[] statements)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        foreach (var statement in statements)
        {
#pragma warning disable CA2100 // Constant statements of this test class.
            await using var command = new MySqlConnector.MySqlCommand(statement, connection);
#pragma warning restore CA2100
            await command.ExecuteNonQueryAsync();
        }
    }
}
