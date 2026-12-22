using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.MoversOverviewQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MoversOverviewQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int ItemsPerDirection = 4;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task A_released_game_has_its_largest_moves_of_a_day_with_every_item_once()
    {
        var overview = await GetAsync();

        var game = Assert.Single(overview.Games);
        Assert.Equal(("cs2", null), (game.Slug, game.NativeCurrencyCode));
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
        await ExecuteAsync("UPDATE games SET is_released = 0");

        Assert.Empty((await GetAsync()).Games);
    }

    [Fact]
    public async Task Runs_one_statement_and_none_when_cached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMoversOverviewQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(ItemsPerDirection, CancellationToken.None);
        await query.GetAsync(ItemsPerDirection, CancellationToken.None);

        Assert.Equal(1, fixture.StatementCounter.Count);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMoversOverviewQuery(fixture.SampleConfiguration));

    private async Task<MoversOverviewReadModel> GetAsync()
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMoversOverviewQuery>().GetAsync(ItemsPerDirection, CancellationToken.None);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync(statement);
    }
}
