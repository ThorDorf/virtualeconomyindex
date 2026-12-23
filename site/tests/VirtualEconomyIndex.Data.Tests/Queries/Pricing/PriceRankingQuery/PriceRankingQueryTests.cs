using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.PriceRankingQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PriceRankingQueryTests(DatabaseFixture fixture)
{
    private const int MaximumStatements = 4;

    private static readonly PriceRankingRequest Request = new("cs2", null, PriceRankingDirection.Cheapest, 1, 10);

    [Fact]
    public async Task Each_item_is_listed_once_in_the_order_that_is_asked()
    {
        var cheapest = (await GetAsync(Request))!;
        var expensive = (await GetAsync(Request with { Direction = PriceRankingDirection.MostExpensive }))!;

        Assert.Null(cheapest.CategoryName);
        Assert.Equal(10, cheapest.Rows.Count);
        Assert.Equal(10, cheapest.Rows.Select(row => row.ItemSlug).Distinct().Count());
        Assert.Equal(cheapest.Rows.OrderBy(row => row.ReferencePrice.Amount), cheapest.Rows);
        Assert.Equal(expensive.Rows.OrderByDescending(row => row.ReferencePrice.Amount), expensive.Rows);
        Assert.True(expensive.Rows[^1].ReferencePrice.Amount > cheapest.Rows[^1].ReferencePrice.Amount);
        Assert.All(cheapest.Rows.Where(row => row.LowestPrice is not null), row => Assert.NotNull(row.LowestMarketplaceSlug));
    }

    [Fact]
    public async Task A_category_holds_the_items_of_the_categories_below_it()
    {
        var category = (await GetAsync(Request with { CategoryPath = "rifles" }))!;

        Assert.False(string.IsNullOrEmpty(category.CategoryName));
        Assert.Contains(category.Rows, row => row.ItemSlug == "ak-47-redline");
        Assert.DoesNotContain(category.Rows, row => row.ItemSlug.EndsWith("-case", StringComparison.Ordinal));
        Assert.Null(await GetAsync(Request with { CategoryPath = "no-such-category" }));
        Assert.Null(await GetAsync(Request with { GameSlug = "no-such-game" }));
    }

    [Fact]
    public async Task A_part_of_the_name_keeps_only_the_items_of_that_name()
    {
        var named = (await GetAsync(Request with { NamePart = "redline" }))!;

        Assert.Contains(named.Rows, row => row.ItemSlug == "ak-47-redline");
        Assert.All(named.Rows, row => Assert.Contains("redline", row.ItemSlug, StringComparison.Ordinal));
        Assert.Empty((await GetAsync(Request with { NamePart = "no-such-name" }))!.Rows);
    }

    [Fact]
    public async Task A_price_from_too_few_marketplaces_is_left_out()
    {
        Assert.All((await GetAsync(Request with { MinimumMarketplaceCount = 3 }))!.Rows, row => Assert.True(row.MarketplaceCount >= 3));
        Assert.Empty((await GetAsync(Request with { MinimumMarketplaceCount = 100 }))!.Rows);
    }

    [Fact]
    public async Task Runs_at_most_four_statements_and_none_when_cached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IPriceRankingQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(Request with { CategoryPath = "rifles" }, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        await query.GetAsync(Request with { CategoryPath = "rifles" }, CancellationToken.None);

        Assert.InRange(statementsOfFirstCall, 1, MaximumStatements);
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddPriceRankingQuery(fixture.SampleConfiguration));

    private async Task<PriceRankingReadModel?> GetAsync(PriceRankingRequest request)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IPriceRankingQuery>().GetAsync(request, CancellationToken.None);
    }
}
