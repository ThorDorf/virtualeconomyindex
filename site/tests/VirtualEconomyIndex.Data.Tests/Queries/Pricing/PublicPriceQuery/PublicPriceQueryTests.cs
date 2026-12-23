using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.PublicPriceQuery;

/// <summary>What may leave the site: our own figures only, never the price list or the history of one source (decision DATA-5).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PublicPriceQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string Game = "cs2";
    private const string ItemSlug = "ak-47-redline";
    private const string CasePath = "/cs2/cases/kilowatt-case/";
    private const int MinimumMarketplaces = 2;
    private const int MaximumListStatements = 3;
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(-1);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task An_item_comes_with_every_version_and_a_case_with_its_case_page()
    {
        var item = await GetItemAsync(ItemSlug);
        var container = await GetItemAsync("kilowatt-case");

        Assert.Equal("/cs2/items/ak-47-redline/", item!.PagePath);
        Assert.True(item.Versions.Count > 1);
        Assert.Contains(item.Versions, version => version is { Slug: "field-tested", IsPriceCurrent: true, Price: > 0m, MarketplaceCount: >= MinimumMarketplaces });
        Assert.Equal(CasePath, container!.PagePath);
    }

    [Fact]
    public async Task A_price_of_a_single_marketplace_is_left_out()
    {
        await ExecuteAsync("UPDATE reference_prices SET marketplace_count = 1");
        await ExecuteAsync("UPDATE reference_price_daily SET marketplace_count = 1");

        var item = await GetItemAsync(ItemSlug);
        var list = await GetItemsAsync(new PagedRequest(1, 100));

        Assert.NotEmpty(item!.Versions);
        Assert.All(item.Versions, version => Assert.Null(version.Price));
        Assert.All(list.Items.SelectMany(entry => entry.Versions), version => Assert.Null(version.Price));
        Assert.Empty(await GetClosesAsync(item.Versions[0].VariantIdentifier));
    }

    [Fact]
    public async Task An_imported_close_is_left_out()
    {
        var identifier = (await GetItemAsync(ItemSlug))!.Versions[0].VariantIdentifier;
        await ExecuteAsync($"UPDATE reference_price_daily SET history_basis = 'Archive', marketplace_count = 3 WHERE variant_identifier = {identifier}");
        var before = await GetClosesAsync(identifier);
        await ExecuteAsync($"UPDATE reference_price_daily SET history_basis = 'Backcast' WHERE variant_identifier = {identifier} AND price_date = '{Yesterday:yyyy-MM-dd}'");

        var after = await GetClosesAsync(identifier);

        Assert.Equal(Yesterday, before[^1].Date);
        Assert.Equal(before.Where(close => close.Date != Yesterday), after);
    }

    [Fact]
    public async Task Hidden_pages_unknown_items_and_games_in_their_own_currency_give_nothing()
    {
        await ExecuteAsync($"UPDATE page_index_states SET state = 'Hidden' WHERE url_path = '{CasePath}' OR url_path = '/cs2/items/kilowatt-case/'");
        Assert.Null(await GetItemAsync("kilowatt-case"));
        Assert.Null(await GetItemAsync("no-such-item"));

        await ExecuteAsync("UPDATE games SET native_currency_identifier = (SELECT identifier FROM currencies WHERE code = 'OSRSCOINS') WHERE slug = 'cs2'");
        try
        {
            Assert.Null(await GetItemAsync(ItemSlug));
            Assert.Equal(0, (await GetItemsAsync(new PagedRequest(1, 100))).TotalCount);
        }
        finally
        {
            // The reset keeps the games table.
            await ExecuteAsync("UPDATE games SET native_currency_identifier = NULL WHERE slug = 'cs2'");
        }
    }

    [Fact]
    public async Task The_pages_of_the_list_hold_every_item_once()
    {
        var all = await GetItemsAsync(new PagedRequest(1, 500));
        var first = await GetItemsAsync(new PagedRequest(1, 10));
        var second = await GetItemsAsync(new PagedRequest(2, 10));

        Assert.Equal(all.TotalCount, all.Items.Select(item => item.Slug).Distinct().Count());
        Assert.Equal(all.Items.Take(20).Select(item => item.Slug), first.Items.Concat(second.Items).Select(item => item.Slug));
        Assert.Empty((await GetItemsAsync(new PagedRequest(1000, 500))).Items);
    }

    [Fact]
    public async Task A_list_of_any_length_takes_three_statements()
    {
        await using var provider = CreateProvider();
        fixture.StatementCounter.Reset();

        await provider.GetRequiredService<IPublicPriceQuery>().GetItemsAsync(Game, new PagedRequest(1, 500), MinimumMarketplaces, CancellationToken.None);

        Assert.InRange(fixture.StatementCounter.Count, 1, MaximumListStatements);
    }

    private ServiceProvider CreateProvider() => fixture.CreateServiceProvider(services => services.AddPublicPriceQuery(fixture.SampleConfiguration));

    private async Task<PublicPriceListReadModel> GetItemsAsync(PagedRequest page)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IPublicPriceQuery>().GetItemsAsync(Game, page, MinimumMarketplaces, CancellationToken.None);
    }

    private async Task<PublicItemReadModel?> GetItemAsync(string slug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IPublicPriceQuery>().GetItemAsync(Game, slug, MinimumMarketplaces, CancellationToken.None);
    }

    private async Task<IReadOnlyList<PublicCloseReadModel>> GetClosesAsync(int variantIdentifier)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IPublicPriceQuery>().GetClosesAsync(variantIdentifier, Yesterday.AddDays(-30), Yesterday, MinimumMarketplaces, CancellationToken.None);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync(statement);
    }
}
