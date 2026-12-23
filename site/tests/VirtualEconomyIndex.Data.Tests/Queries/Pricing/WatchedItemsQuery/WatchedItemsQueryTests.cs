using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.WatchedItemsQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class WatchedItemsQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int HistoryDays = 30;
    private const int MaximumStatements = 6;
    private const string Item = "/cs2/items/ak-47-redline/";
    private const string Version = "/cs2/items/ak-47-redline/stattrak-field-tested/";
    private const string Case = "/cs2/cases/kilowatt-case/";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Items_versions_and_cases_come_back_in_the_order_asked_for()
    {
        var items = await GetAsync((Case, Today), (Version, Today), (Item, Today));

        Assert.Equal([Case, Version, Item], items.Select(item => item.Path));
        Assert.All(items, item =>
        {
            Assert.True(item.Price > 0m);
            Assert.Equal("USD", item.CurrencyCode);
            Assert.Equal("cs2", item.GameSlug);
            Assert.Null(item.PriceWhenAdded);
            Assert.InRange(item.Closes.Count, 2, HistoryDays);
            Assert.Equal(item.Closes.OrderBy(close => close.Date), item.Closes);
        });
        Assert.Null(items[0].VersionLabel);
        Assert.Equal((Item, "stattrak-field-tested"), (items[1].PagePath, items[1].VersionSlug));
        Assert.Equal(items[2].ItemIdentifier, items[1].ItemIdentifier);
        Assert.NotEqual(items[2].VariantIdentifier, items[1].VariantIdentifier);
        Assert.NotEqual(items[2].Price, items[1].Price);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(60)]
    public async Task The_price_when_added_is_the_close_of_that_day(int daysAgo)
    {
        var addedOn = Today.AddDays(-daysAgo);
        var identifier = (await GetAsync((Item, Today)))[0].VariantIdentifier;
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = 10 WHERE variant_identifier = {identifier} AND price_date = '{addedOn:yyyy-MM-dd}'");
        await ExecuteAsync($"UPDATE reference_prices SET price = 12 WHERE variant_identifier = {identifier}");

        var item = Assert.Single(await GetAsync((Item, addedOn)));

        Assert.Equal(10m, item.PriceWhenAdded);
        Assert.Equal(20m, item.ChangePercentSinceAdded);
        Assert.All(item.Closes, close => Assert.True(close.Date >= Today.AddDays(-HistoryDays)));
    }

    [Fact]
    public async Task The_default_version_and_its_item_name_each_other_as_alias()
    {
        var item = Assert.Single(await GetAsync((Item, Today)));
        var alias = Assert.Single(await GetAsync((item.AliasPath!, Today)));

        Assert.Equal((item.VariantIdentifier, Item), (alias.VariantIdentifier, alias.AliasPath));
        Assert.Null(Assert.Single(await GetAsync((Version, Today))).AliasPath);
    }

    [Fact]
    public async Task A_price_no_marketplace_has_shown_for_days_is_not_current()
    {
        Assert.True(Assert.Single(await GetAsync((Item, Today))).IsPriceCurrent);
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET last_seen_at_utc = '2026-12-01'");

        var item = Assert.Single(await GetAsync((Item, Today)));

        Assert.False(item.IsPriceCurrent);
        Assert.NotNull(item.Price);
        Assert.Null(item.ChangePercent24Hours);
    }

    [Fact]
    public async Task Unknown_and_hidden_pages_and_unknown_versions_are_left_out()
    {
        await ExecuteAsync($"UPDATE page_index_states SET state = 'Hidden' WHERE url_path = '{Case}'");

        Assert.Empty(await GetAsync((Case, Today), ("/cs2/items/no-such-item/", Today), (Item + "no-such-version/", Today)));
        Assert.Empty(await GetAsync());
    }

    [Fact]
    public async Task A_game_with_its_own_currency_gives_prices_in_it()
    {
        await ExecuteAsync("UPDATE games SET native_currency_identifier = (SELECT identifier FROM currencies WHERE code = 'OSRSCOINS') WHERE slug = 'cs2'");
        try
        {
            Assert.Equal("OSRSCOINS", Assert.Single(await GetAsync((Item, Today))).CurrencyCode);
        }
        finally
        {
            // The reset keeps the games table.
            await ExecuteAsync("UPDATE games SET native_currency_identifier = NULL WHERE slug = 'cs2'");
        }
    }

    [Fact]
    public async Task The_number_of_statements_does_not_grow_with_the_list()
    {
        await using var provider = CreateProvider();
        fixture.StatementCounter.Reset();

        await provider.GetRequiredService<IWatchedItemsQuery>().GetAsync(
            [new(Item, Today.AddDays(-90)), new(Version, Today), new(Case, Today)], HistoryDays, CancellationToken.None);

        Assert.InRange(fixture.StatementCounter.Count, 1, MaximumStatements);
    }

    private ServiceProvider CreateProvider() => fixture.CreateServiceProvider(services => services.AddWatchedItemsQuery(fixture.SampleConfiguration));

    private async Task<IReadOnlyList<WatchedItemReadModel>> GetAsync(params (string Path, DateOnly AddedOn)[] entries)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IWatchedItemsQuery>().GetAsync(
            entries.Select(entry => new WatchedItemRequest(entry.Path, entry.AddedOn)).ToList(), HistoryDays, CancellationToken.None);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync(statement);
    }
}
