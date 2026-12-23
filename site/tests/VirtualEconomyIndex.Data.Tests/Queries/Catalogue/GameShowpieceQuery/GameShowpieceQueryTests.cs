using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameShowpieceQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_configured_item_stands_for_its_game()
    {
        var showpiece = Assert.Single(await GetAsync("ak-47-redline"), entry => entry.GameSlug == "cs2");

        Assert.Equal("ak-47-redline", showpiece.ItemSlug);
        Assert.Equal("USD", showpiece.CurrencyCode);
        Assert.True(showpiece.Price > 0m);
        Assert.True(showpiece.Closes.Zip(showpiece.Closes.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
    }

    [Fact]
    public async Task Without_a_configured_item_the_dearest_one_with_a_picture_does()
    {
        // The sample items have no pictures.
        await using (var connection = fixture.CreateBulkConnection())
        {
            await connection.OpenAsync();
            await using var command = new MySqlCommand("UPDATE items SET image_source_url = CONCAT('picture-', identifier)", connection);
            await command.ExecuteNonQueryAsync();
        }

        var showpiece = Assert.Single(await GetAsync("no-such-item"), entry => entry.GameSlug == "cs2");
        var other = Assert.Single(await GetAsync("ak-47-redline"), entry => entry.GameSlug == "cs2");

        Assert.NotNull(showpiece.ImageSourceUrl);
        Assert.True(showpiece.Price >= other.Price);
    }

    private async Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(string itemSlug)
    {
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddGameShowpieceQuery(fixture.SampleConfiguration);
            services.PostConfigure<GameShowpieceQueryOptions>(options => options.ItemSlugs["cs2"] = itemSlug);
        });
        return await provider.GetRequiredService<IGameShowpieceQuery>().GetAsync(CancellationToken.None);
    }
}
