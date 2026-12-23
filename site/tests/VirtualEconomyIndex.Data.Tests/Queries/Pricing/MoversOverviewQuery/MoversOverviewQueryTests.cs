using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.MoversOverviewQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MoversOverviewQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int ItemsPerDirection = 4;
    private const int WallItemCount = 5;

    /// <summary>The items that moved in the sample data have hidden pages; here every item page is served.</summary>
    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync("UPDATE page_index_states SET state = 'NoIndex' WHERE page_type = 'Item'");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task A_released_game_has_its_largest_moves_of_a_day_with_every_item_once()
    {
        var overview = await GetAsync();

        var game = Assert.Single(overview.Games);
        Assert.Equal(("cs2", null, MoversWindowKeys.Hours24), (game.Slug, game.NativeCurrencyCode, game.WindowKey));
        Assert.Equal(DateTimeKind.Utc, overview.CalculatedAtUtc!.Value.Kind);
        foreach (var items in new[] { game.Gainers, game.Losers })
        {
            Assert.InRange(items.Count, 1, ItemsPerDirection);
            Assert.Equal(items.Count, items.Select(item => item.ItemSlug).Distinct().Count());
        }

        Assert.Equal(game.Gainers.OrderByDescending(item => item.ChangePercent), game.Gainers);
        Assert.Equal(game.Losers.OrderBy(item => item.ChangePercent), game.Losers);
        Assert.All(game.Gainers, item => Assert.True(item.ChangePercent > 0m));
        Assert.All(game.Losers, item => Assert.True(item.ChangePercent < 0m));
    }

    [Fact]
    public async Task The_wall_has_the_largest_moves_with_the_most_money_first()
    {
        // The largest rise gets the smallest market, so it is on the wall for its move and stands last.
        var largestRise = Assert.Single((await GetAsync()).Games).Gainers[0].ItemSlug;
        await ExecuteAsync($"UPDATE reference_prices AS price JOIN item_variants AS variant ON variant.identifier = price.variant_identifier JOIN items AS item ON item.identifier = variant.item_identifier SET price.listed_value = 0.01 WHERE item.slug = '{largestRise}'");

        var game = Assert.Single((await GetAsync()).Games);
        var wall = game.WallItems;

        Assert.Equal(WallItemCount, wall.Count);
        Assert.Equal(wall.Count, wall.Select(item => item.ItemSlug).Distinct().Count());
        Assert.Equal(largestRise, wall[^1].ItemSlug);
        Assert.All(game.Gainers.Take(2).Concat(game.Losers.Take(2)), item => Assert.Contains(wall, tile => tile.ItemSlug == item.ItemSlug));
    }

    [Theory]
    [InlineData(MoversWindowKeys.Days7)]
    [InlineData(MoversWindowKeys.Days30)]
    public async Task A_game_without_a_move_in_a_day_has_its_week_or_month(string windowKey)
    {
        await ExecuteAsync("DELETE FROM movers_snapshots WHERE window_key <> '24-hours'");
        await ExecuteAsync($"UPDATE movers_snapshots SET window_key = '{windowKey}'");

        var game = Assert.Single((await GetAsync()).Games);

        Assert.Equal(windowKey, game.WindowKey);
        Assert.NotEmpty(game.Gainers);
        Assert.NotEmpty(game.WallItems);
    }

    [Fact]
    public async Task An_item_whose_page_is_hidden_is_left_out()
    {
        await ExecuteAsync("UPDATE page_index_states SET state = 'Hidden' WHERE page_type IN ('Item', 'Container')");

        var overview = await GetAsync();

        Assert.Empty(overview.Games);
        Assert.Null(overview.CalculatedAtUtc);
    }

    [Fact]
    public async Task A_game_that_is_not_released_is_left_out()
    {
        // The games come from the migrations, so a reset does not bring this value back.
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug = 'cs2'");
        try
        {
            Assert.Empty((await GetAsync()).Games);
        }
        finally
        {
            await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'cs2'");
        }
    }

    [Fact]
    public async Task Runs_one_statement_and_none_when_cached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMoversOverviewQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(ItemsPerDirection, WallItemCount, CancellationToken.None);
        await query.GetAsync(ItemsPerDirection, WallItemCount, CancellationToken.None);

        Assert.Equal(1, fixture.StatementCounter.Count);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMoversOverviewQuery(fixture.SampleConfiguration));

    private async Task<MoversOverviewReadModel> GetAsync()
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMoversOverviewQuery>().GetAsync(ItemsPerDirection, WallItemCount, CancellationToken.None);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync(statement);
    }
}
