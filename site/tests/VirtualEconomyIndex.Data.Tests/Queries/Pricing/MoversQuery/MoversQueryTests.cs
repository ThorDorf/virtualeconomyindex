using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.MoversQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MoversQueryTests
{
    private const string GameSlug = "cs2";
    private const int MaximumStatements = 2;

    private readonly DatabaseFixture fixture;

    public MoversQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();

        Assert.NotNull(provider.GetRequiredService<IMoversQuery>());
    }

    [Fact]
    public async Task GainersOfTwentyFourHoursAreRankedByDescendingChange()
    {
        var movers = await GetAsync(GameSlug, MoversWindowKeys.Hours24, MoversDirection.Gainers);

        Assert.NotNull(movers);
        Assert.Equal(GameSlug, movers.Game.Slug);
        Assert.Equal(MoversWindowKeys.Hours24, movers.WindowKey);
        Assert.Equal(MoversDirection.Gainers, movers.Direction);
        Assert.Equal(10, movers.Rows.Count);
        Assert.Equal(Enumerable.Range(1, 10).ToArray(), movers.Rows.Select(row => row.Position).ToArray());
        Assert.Equal(movers.Rows.Select(row => row.ChangePercent).OrderByDescending(change => change).ToArray(), movers.Rows.Select(row => row.ChangePercent).ToArray());
        Assert.NotNull(movers.CalculatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, movers.CalculatedAtUtc.Value.Kind);
        Assert.All(movers.Rows, row =>
        {
            Assert.False(string.IsNullOrEmpty(row.ItemName));
            Assert.False(string.IsNullOrEmpty(row.ItemSlug));
            Assert.False(string.IsNullOrEmpty(row.VariantLabel));
            Assert.False(string.IsNullOrEmpty(row.VariantSlug));
            Assert.Equal("USD", row.Price.CurrencyCode);
            Assert.Null(row.Price.MarketplaceName);
            Assert.Null(row.Price.MarketplaceSlug);
            Assert.Equal(movers.CalculatedAtUtc, row.Price.ObservedAtUtc);
            Assert.True(row.ChangePercent > 0m);
            Assert.True(row.Price.Amount > 0m);
        });
    }

    [Fact]
    public async Task LosersOfSevenDaysAreRankedByAscendingChange()
    {
        var movers = await GetAsync(GameSlug, MoversWindowKeys.Days7, MoversDirection.Losers);

        Assert.NotNull(movers);
        Assert.Equal(10, movers.Rows.Count);
        Assert.Equal(Enumerable.Range(1, 10).ToArray(), movers.Rows.Select(row => row.Position).ToArray());
        Assert.Equal(movers.Rows.Select(row => row.ChangePercent).OrderBy(change => change).ToArray(), movers.Rows.Select(row => row.ChangePercent).ToArray());
        Assert.All(movers.Rows, row => Assert.True(row.ChangePercent < 0m));
    }

    [Fact]
    public async Task ACaseLinksToItsCasePageAndASkinHasNoCasePath()
    {
        const string condition = "WHERE direction = 'Gainers' AND window_key = @windowKey AND position = 1";
        await using var connection = new MySqlConnector.MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@windowKey", MoversWindowKeys.Days30);
        command.CommandText = "SELECT variant_identifier FROM movers_snapshots " + condition;
        var original = await command.ExecuteScalarAsync();
        command.Parameters.AddWithValue("@original", original);
        command.CommandText = """
            UPDATE movers_snapshots SET variant_identifier = (
                SELECT item.default_variant_identifier FROM containers AS container
                JOIN items AS item ON item.identifier = container.item_identifier
                WHERE item.slug = 'kilowatt-case')
            """ + " " + condition;
        try
        {
            Assert.Equal(1, await command.ExecuteNonQueryAsync());

            var movers = await GetAsync(GameSlug, MoversWindowKeys.Days30, MoversDirection.Gainers);

            Assert.NotNull(movers);
            Assert.Equal("/cs2/cases/kilowatt-case/", movers.Rows[0].ContainerUrlPath);
            Assert.All(movers.Rows.Skip(1), row => Assert.Null(row.ContainerUrlPath));
        }
        finally
        {
            command.CommandText = "UPDATE movers_snapshots SET variant_identifier = @original " + condition;
            await command.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task WindowOfOneDayThrows()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMoversQuery>();

        await Assert.ThrowsAsync<ArgumentException>(
            () => query.GetAsync(GameSlug, "1-day", MoversDirection.Gainers, CancellationToken.None));
    }

    [Fact]
    public async Task UnknownGameIsNull()
    {
        var movers = await GetAsync("unknown-game", MoversWindowKeys.Hours24, MoversDirection.Gainers);

        Assert.Null(movers);
    }

    [Fact]
    public async Task RunsAtMostTwoStatementsAndNoneWhenCached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMoversQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(GameSlug, MoversWindowKeys.Days30, MoversDirection.Gainers, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        var second = await query.GetAsync(GameSlug, MoversWindowKeys.Days30, MoversDirection.Gainers, CancellationToken.None);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotEmpty(first.Rows);
        Assert.True(statementsOfFirstCall <= MaximumStatements, $"The query ran {statementsOfFirstCall} statements.");
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesTheUniqueKeyOfMoversSnapshots()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM movers_snapshots WHERE game_identifier = 1 AND window_key = '7-days' AND direction = 'Losers'",
            "movers_snapshots",
            "uq_movers_snapshots_game_window_direction_position");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMoversQuery(fixture.SampleConfiguration));

    private async Task<MoversReadModel?> GetAsync(string gameSlug, string windowKey, MoversDirection direction)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMoversQuery>().GetAsync(gameSlug, windowKey, direction, CancellationToken.None);
    }
}
