using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.HighAlchemyQuery;

/// <summary>A rune of 100 coins and three items of which two give more coins than they cost.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HighAlchemyQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(-1);
    private static readonly HighAlchemyRequest Request = new("osrs", "Nature rune", ["TestSource"], 7);

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await AddItemAsync(900001, "Nature rune", 100m, 108, 18000);
        await AddItemAsync(900002, "Fire staff", 9000m, 9600, 70);
        await AddItemAsync(900003, "Onyx bolts", 8000m, 9000, 11000);
        await AddItemAsync(900004, "Too expensive", 9550m, 9600, 70);
        await AddVolumeAsync(900002, "TestSource", 1, 100);
        await AddVolumeAsync(900002, "TestSource", 2, 300);
        await AddVolumeAsync(900002, "OtherSource", 1, 9000);
        await AddVolumeAsync(900002, "TestSource", 30, 9000);
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Only_items_that_give_more_coins_than_they_and_the_rune_cost_are_listed()
    {
        var alchemy = (await GetAsync(Request))!;

        Assert.Equal(100m, alchemy.RunePrice);
        Assert.Equal([("Onyx bolts", 900m), ("Fire staff", 500m)], alchemy.Items.Select(item => (item.Name, item.ProfitPerCast)));
        Assert.Equal([11000, 70], alchemy.Items.Select(item => item.BuyLimit));
    }

    [Fact]
    public async Task The_volume_is_the_average_of_the_window_from_the_named_sources()
    {
        var items = (await GetAsync(Request))!.Items;

        Assert.Null(items[0].DailyVolume);
        Assert.Equal(200m, items[1].DailyVolume);
    }

    [Fact]
    public async Task Without_the_game_or_the_rune_there_is_no_answer()
    {
        Assert.Null(await GetAsync(Request with { GameSlug = "no-such-game" }));
        Assert.Null(await GetAsync(Request with { RuneName = "No such rune" }));
    }

    private async Task<HighAlchemyReadModel?> GetAsync(HighAlchemyRequest request)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddHighAlchemyQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IHighAlchemyQuery>().GetAsync(request, CancellationToken.None);
    }

    private async Task AddItemAsync(int identifier, string name, decimal price, int alchemyValue, int buyLimit)
    {
        var attributes = GameAttributeSerializer.Serialize(new OldSchoolRuneScapeItem(identifier, false, buyLimit, null, alchemyValue, null));
        await ExecuteAsync($"""
            INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, attributes, updated_at_utc, created_at_utc)
                SELECT {identifier}, identifier, 60, {identifier}, {name}, {identifier}, 'Active', {attributes}, UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
            INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
                SELECT {identifier}, identifier, {identifier}, 'standard', 'Standard', 1, 'Active', UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
            UPDATE items SET default_variant_identifier = {identifier} WHERE identifier = {identifier};
            INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc)
                VALUES ({identifier}, {price}, 1, 0, 0, UTC_TIMESTAMP(), UTC_TIMESTAMP());
            """);
    }

    private Task AddVolumeAsync(int identifier, string sourceName, int daysAgo, int volume)
    {
        var date = Yesterday.AddDays(1 - daysAgo).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return ExecuteAsync($"""
            INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc)
                VALUES ({identifier}, {sourceName}, {date}, 'AverageSale', 1, 'XXX', {volume}, UTC_TIMESTAMP());
            """);
    }

    private async Task ExecuteAsync(FormattableString statement)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlInterpolatedAsync(statement);
    }
}
