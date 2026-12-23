using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.HigherOrLowerItemsQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HigherOrLowerItemsQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int MaximumStatements = 3;
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(-1);

    private static readonly HigherOrLowerItemsRequest Request = new("cs2", Yesterday.AddDays(-13), Yesterday, 1m, 2, 20, 400);

    /// <summary>The sample items have no pictures; every item but one gets a key here.</summary>
    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync("UPDATE items SET image_source_url = CONCAT('key-', slug) WHERE slug <> 'ak-47-redline'");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Items_carry_the_closing_price_of_the_newest_day_and_meet_every_limit()
    {
        var read = await GetAsync(Request);

        Assert.NotNull(read);
        Assert.Equal(Yesterday, read.PriceDate);
        Assert.True(read.Items.Count > 10, $"Only {read.Items.Count} items.");
        Assert.Equal(read.Items.Count, read.Items.Select(item => item.ItemName).Distinct().Count());
        Assert.All(read.Items, item =>
        {
            Assert.True(item.ClosePrice >= 1m);
            Assert.StartsWith("key-", item.ImageSourceUrl, StringComparison.Ordinal);
        });
        Assert.DoesNotContain(read.Items, item => item.ItemName == "AK-47 | Redline");
        Assert.Contains(read.Items, item => item.ItemPagePath is not null);
    }

    [Fact]
    public async Task A_higher_limit_gives_fewer_items_and_the_count_is_capped()
    {
        var all = (await GetAsync(Request))!.Items;

        Assert.Equal(all.Take(3).ToArray(), (await GetAsync(Request with { MaximumItemCount = 3 }))!.Items);
        Assert.Equal(
            all.Where(item => item.ClosePrice >= 50m).ToArray(),
            (await GetAsync(Request with { MinimumPrice = 50m }))!.Items);
        Assert.Empty((await GetAsync(Request with { MinimumMarketplaceCount = 100 }))!.Items);
        Assert.Empty((await GetAsync(Request with { MinimumQuantity = int.MaxValue }))!.Items);
    }

    [Fact]
    public async Task Items_without_a_picture_are_there_only_when_none_is_required()
    {
        Assert.Contains((await GetAsync(Request with { RequiresPicture = false }))!.Items, item => item.ItemName == "AK-47 | Redline" && item.ImageSourceUrl is null);
    }

    [Fact]
    public async Task A_game_chosen_by_its_trades_has_the_most_traded_items_of_the_days_before_the_round()
    {
        var items = (await GetAsync(Request))!.Items;
        var (rare, often, most, tooLate) = (items[0], items[1], items[2], items[3]);
        await AddTradesAsync(rare, Yesterday.AddDays(-1), 100m, 5);
        await AddTradesAsync(often, Yesterday.AddDays(-1), 1m, 500);
        await AddTradesAsync(most, Yesterday.AddDays(-7), 10m, 500);
        await AddTradesAsync(tooLate, Yesterday, 100m, 500);

        var request = Request with { Trades = new HigherOrLowerTradesRequest(["TestTrades"], 7, 10) };

        Assert.Equal([most.VariantIdentifier, often.VariantIdentifier], (await GetAsync(request))!.Items.Select(item => item.VariantIdentifier));
        Assert.Empty((await GetAsync(request with { Trades = new HigherOrLowerTradesRequest(["OtherSource"], 7, 10) }))!.Items);
    }

    [Fact]
    public async Task Days_built_from_imported_history_are_skipped()
    {
        await ExecuteAsync("UPDATE reference_price_daily SET history_basis = 'Backcast' WHERE price_date >= '2026-12-30'");

        Assert.Equal(new DateOnly(2026, 12, 29), (await GetAsync(Request))!.PriceDate);
    }

    [Theory]
    [InlineData("2026-12-15", false)]
    [InlineData("2027-01-01 06:00", true)]
    public async Task An_item_without_a_current_price_is_left_out_unless_it_lost_the_price_after_the_day(string priceChangedAtUtc, bool isExpected)
    {
        var item = (await GetAsync(Request))!.Items[0];
        await ExecuteAsync($"UPDATE reference_prices SET price = NULL, price_changed_at_utc = '{priceChangedAtUtc}' WHERE variant_identifier = {item.VariantIdentifier}");

        Assert.Equal(isExpected, (await GetAsync(Request))!.Items.Any(candidate => candidate.VariantIdentifier == item.VariantIdentifier));
    }

    [Fact]
    public async Task The_path_of_a_hidden_item_page_is_left_out()
    {
        await ExecuteAsync("UPDATE page_index_states SET state = 'Hidden' WHERE page_type = 'Item'");

        Assert.All((await GetAsync(Request))!.Items, item => Assert.Null(item.ItemPagePath));
    }

    [Fact]
    public async Task An_unknown_game_or_a_range_without_prices_is_null()
    {
        Assert.Null(await GetAsync(Request with { GameSlug = "unknown-game" }));
        Assert.Null(await GetAsync(Request with { OldestPriceDate = new DateOnly(2020, 1, 1), NewestPriceDate = new DateOnly(2020, 1, 2) }));
    }

    [Fact]
    public async Task The_first_hour_with_enough_items_gives_its_prices_and_later_hours_do_not_change_them()
    {
        var day = Yesterday;
        var firstHour = day.ToDateTime(new TimeOnly(5, 0), DateTimeKind.Utc);
        await ExecuteAsync($"DELETE FROM reference_price_hourly WHERE bucket_start_utc < '{firstHour:yyyy-MM-dd HH:mm:ss}'");
        await ExecuteAsync("UPDATE reference_price_hourly SET marketplace_count = 3, total_quantity = 50");

        var first = await GetOfFirstHourAsync(day, firstHour.AddHours(1), 10);
        await ExecuteAsync($"UPDATE reference_price_hourly SET price = price * 2 WHERE bucket_start_utc > '{firstHour:yyyy-MM-dd HH:mm:ss}'");
        var later = await GetOfFirstHourAsync(day, firstHour.AddHours(9), 10);

        Assert.NotNull(first);
        Assert.Equal(day, first.PriceDate);
        Assert.True(first.Items.Count > 10, $"Only {first.Items.Count} items.");
        Assert.All(first.Items, item => Assert.True(item.ClosePrice >= 1m));
        Assert.Equal(first.Items, later!.Items);
        Assert.Null(await GetOfFirstHourAsync(day, firstHour, 10));
        Assert.Null(await GetOfFirstHourAsync(day, firstHour.AddHours(9), 100_000));
    }

    [Fact]
    public async Task The_newest_day_is_read_once_for_all_games()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IHigherOrLowerItemsQuery>();
        await query.GetAsync(Request, CancellationToken.None);

        fixture.StatementCounter.Reset();
        await query.GetAsync(Request with { GameSlug = "osrs" }, CancellationToken.None);

        // The game and its items, not the day.
        Assert.Equal(2, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task Runs_at_most_three_statements_and_none_when_cached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IHigherOrLowerItemsQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(Request, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        await query.GetAsync(Request, CancellationToken.None);

        Assert.InRange(statementsOfFirstCall, 1, MaximumStatements);
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddHigherOrLowerItemsQuery(fixture.SampleConfiguration));

    private async Task<HigherOrLowerItemsReadModel?> GetAsync(HigherOrLowerItemsRequest request)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IHigherOrLowerItemsQuery>().GetAsync(request, CancellationToken.None);
    }

    private async Task<HigherOrLowerItemsReadModel?> GetOfFirstHourAsync(DateOnly day, DateTime beforeHourUtc, int minimumItemCount)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IHigherOrLowerItemsQuery>().GetOfFirstHourAsync(
            Request with { OldestPriceDate = day, NewestPriceDate = day }, beforeHourUtc, minimumItemCount, CancellationToken.None);
    }

    private Task AddTradesAsync(HigherOrLowerItemReadModel item, DateOnly date, decimal price, int volume) => ExecuteAsync(FormattableString.Invariant(
        $"INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) VALUES ({item.VariantIdentifier}, 'TestTrades', '{date:yyyy-MM-dd}', 'MedianSale', {price}, 'USD', {volume}, '2027-01-01')"));

    private async Task ExecuteAsync(string statement)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync(statement);
    }
}
