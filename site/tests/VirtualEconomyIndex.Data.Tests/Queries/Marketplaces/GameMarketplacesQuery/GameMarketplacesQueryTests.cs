using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Marketplaces;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameMarketplacesQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_first_game_has_its_marketplaces_with_the_most_prices_first_and_shares_that_add_up()
    {
        var game = (await GetAsync())[0];

        Assert.Equal("cs2", game.GameSlug);
        Assert.Equal(4, game.Marketplaces.Count);
        Assert.Equal(game.Marketplaces.OrderByDescending(place => place.PriceCount).Select(place => place.Slug), game.Marketplaces.Select(place => place.Slug));
        Assert.Equal(1m, game.Marketplaces.Sum(place => place.CheapestShare), 3);
        Assert.All(game.Marketplaces, place => Assert.True(place.PriceCount > 0));
    }

    [Fact]
    public async Task Prices_older_than_a_few_hours_count_until_they_expire()
    {
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET last_seen_at_utc = @at", DatabaseFixture.SampleNowUtc.AddHours(-20));
        Assert.Equal(4, (await GetAsync())[0].Marketplaces.Count);

        await ExecuteAsync("UPDATE marketplace_listing_summaries SET last_seen_at_utc = @at", DatabaseFixture.SampleNowUtc.AddDays(-30));
        Assert.Empty(await GetAsync());
    }

    private async Task<IReadOnlyList<GameMarketplacesReadModel>> GetAsync()
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IGameMarketplacesQuery>().GetAsync(CancellationToken.None);
    }

    private async Task ExecuteAsync(string commandText, DateTime at)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class; the value is a parameter.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@at", at);
        await command.ExecuteNonQueryAsync();
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddGameMarketplacesQuery(fixture.SampleConfiguration));
}
