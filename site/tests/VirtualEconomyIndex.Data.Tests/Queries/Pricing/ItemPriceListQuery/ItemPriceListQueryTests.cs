using System.Globalization;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.ItemPriceListQuery;

/// <summary>The price lists against four items of the unreleased game, the last with an old price only.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemPriceListQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly LastDate = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(-1);

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        // Price a year ago, 30 days ago and now; units traded per day.
        await AddItemAsync(900001, "Dragon bones", "Indexable", (365, 1500m), (30, 3000m), (0, 4500m), volume: 1000);
        await AddItemAsync(900002, "Big bones", "Hidden", (362, 300m), (30, 300m), (0, 330m), volume: 2000);
        await AddItemAsync(900003, "Young bones", null, (100, 10m), (30, 10m), (0, 9m), volume: 5);
        await AddItemAsync(900004, "Forgotten bones", null, (365, 10m), (300, 10m), (200, 10m), volume: 0);
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_most_traded_items_are_ranked_by_value_and_not_by_units()
    {
        var list = await GetAsync([]);

        Assert.Equal(LastDate, list!.LastDate);
        Assert.Equal(["Dragon bones", "Big bones", "Young bones"], list.Rows.Select(row => row.Name));

        // Two of the ten days of the window have trades; the other eight count as nothing traded.
        Assert.Equal(200m, list.Rows[0].DailyVolume);
        Assert.Equal(900_000m, list.Rows[0].DailyValue);
        Assert.Equal(list.Rows.Sum(row => row.DailyValue), list.TotalDailyValue);
        Assert.Equal(3, list.TotalItemCount);
        Assert.Equal([3000m, 4500m], list.Rows[0].MonthCloses);
        Assert.All(list.Rows, row => Assert.Equal(row.MonthCloses, row.RecentCloses.Select(close => close.Price)));
    }

    [Fact]
    public async Task The_changes_use_the_close_nearest_to_the_day_and_are_missing_without_one()
    {
        var list = await GetAsync([]);

        Assert.Equal(200m, list!.Rows[0].ChangeWindowPercent);
        Assert.Equal(50m, list.Rows[0].ChangeMonthPercent);
        Assert.Equal(10m, list.Rows[1].ChangeWindowPercent);
        Assert.Null(list.Rows[2].ChangeWindowPercent);
        Assert.Equal(-10m, list.Rows[2].ChangeMonthPercent);
    }

    [Fact]
    public async Task Only_a_page_that_is_not_hidden_is_linked_and_only_charted_rows_carry_closes()
    {
        var list = await GetAsync([], chartItemCount: 1);

        Assert.Equal("/osrs/items/900001/", list!.Rows[0].UrlPath);
        Assert.Null(list.Rows[1].UrlPath);
        Assert.Null(list.Rows[2].UrlPath);
        Assert.NotEmpty(list.Rows[0].Closes);
        Assert.Empty(list.Rows[1].Closes);
    }

    [Fact]
    public async Task Every_named_item_with_a_year_of_prices_carries_its_closes()
    {
        var list = await GetAsync(["Big bones", "Dragon bones"], chartItemCount: 1);

        Assert.All(list!.Rows, row => Assert.Equal(row.PriceBeforeWindow is not null, row.Closes.Count > 0));
        Assert.True(list.Rows.Count(row => row.Closes.Count > 0) > 1);
    }

    [Fact]
    public async Task The_chart_starts_at_the_close_the_yearly_change_is_measured_from()
    {
        await ExecuteAsync($"INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value) VALUES (900001, '{LastDate.AddDays(-370):yyyy-MM-dd}', 9999, 1, 0, 0)");

        var row = (await GetAsync([]))!.Rows[0];

        Assert.Equal(1500m, row.PriceBeforeWindow);
        Assert.Equal(row.PriceBeforeWindow, row.Closes[0].Price);
    }

    [Fact]
    public async Task A_named_item_with_too_few_days_of_trades_shows_none()
    {
        var list = await GetAsync(["Big bones"], minimumTradedDays: 3);

        Assert.Null(Assert.Single(list!.Rows).DailyVolume);
        Assert.Null(list.Rows[0].DailyValue);
    }

    [Fact]
    public async Task A_named_list_holds_the_named_items_that_have_a_recent_price()
    {
        var list = await GetAsync(["big bones", "Young bones", "Forgotten bones", "No such bones"]);

        Assert.Equal(["Big bones", "Young bones"], list!.Rows.Select(row => row.Name));
    }

    [Fact]
    public async Task A_shorter_window_compares_with_a_later_close()
    {
        await using var provider = CreateProvider();
        await ExecuteAsync($"INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value) VALUES (900001, '{LastDate.AddDays(-90):yyyy-MM-dd}', 777, 1, 0, 0)");

        var list = await provider.GetRequiredService<IItemPriceListQuery>().GetAsync(Request([], 5) with { ChangeWindowDays = 90 }, CancellationToken.None);

        Assert.Equal(777m, list!.Rows[0].PriceBeforeWindow);
        Assert.Equal(777m, list.Rows[0].Closes[0].Price);
    }

    [Fact]
    public async Task An_unknown_game_has_no_list()
    {
        await using var provider = CreateProvider();

        Assert.Null(await provider.GetRequiredService<IItemPriceListQuery>().GetAsync(Request([], 5) with { GameSlug = "no-game" }, CancellationToken.None));
    }

    private static ItemPriceListRequest Request(IReadOnlyList<string> names, int chartItemCount) =>
        new("osrs", "test", names, 50, ["TestSource"], 10, 2, 7, 365, chartItemCount);

    private async Task<ItemPriceListReadModel?> GetAsync(IReadOnlyList<string> names, int chartItemCount = 5, int minimumTradedDays = 2)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IItemPriceListQuery>().GetAsync(Request(names, chartItemCount) with { MinimumTradedDays = minimumTradedDays }, CancellationToken.None);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddItemPriceListQuery(fixture.SampleConfiguration));

    private async Task AddItemAsync(
        int identifier,
        string name,
        string? pageState,
        (int DaysAgo, decimal Price) first,
        (int DaysAgo, decimal Price) second,
        (int DaysAgo, decimal Price) last,
        int volume)
    {
        var statement = new StringBuilder();
        statement.Append(CultureInfo.InvariantCulture, $"""
            INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
                SELECT {identifier}, identifier, 60, '{identifier}', '{name}', '{identifier}', 'Active', UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
            INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
                SELECT {identifier}, identifier, {identifier}, 'standard', 'Standard', 1, 'Active', UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
            UPDATE items SET default_variant_identifier = {identifier} WHERE identifier = {identifier};
            """);
        foreach (var (daysAgo, price) in new[] { first, second, last })
        {
            statement.Append(CultureInfo.InvariantCulture, $"""
                INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value)
                    VALUES ({identifier}, '{LastDate.AddDays(-daysAgo):yyyy-MM-dd}', {price}, 1, 0, 0);
                """);
        }

        foreach (var daysAgo in volume > 0 ? new[] { 0, 1 } : [])
        {
            statement.Append(CultureInfo.InvariantCulture, $"""
                INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc)
                    VALUES ({identifier}, 'TestSource', '{LastDate.AddDays(-daysAgo):yyyy-MM-dd}', 'AverageSale', {last.Price}, 'XXX', {volume}, UTC_TIMESTAMP());
                """);
        }

        if (pageState is not null)
        {
            statement.Append(CultureInfo.InvariantCulture, $"""
                INSERT INTO page_index_states (page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc, created_at_utc)
                    SELECT 'Item', identifier, {identifier}, '/osrs/items/{identifier}/', '{pageState}', 1, 0, UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
                """);
        }

        await ExecuteAsync(statement.ToString());
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // Only constants of this test.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
