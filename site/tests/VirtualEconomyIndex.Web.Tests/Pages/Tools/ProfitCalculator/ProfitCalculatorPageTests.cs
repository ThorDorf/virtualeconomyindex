using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ProfitCalculator;

[Trait("Category", "Integration")]
public sealed class ProfitCalculatorPageTests : IDisposable
{
    private const string PagePath = "/cs2/tools/profit-calculator/";
    private static readonly DateOnly CheckedOn = new(2026, 12, 1);

    private readonly ToolPageHost host = CreateHost(
        Fee("Alpha", 0m, 2m, 1m, isConfirmed: true),
        Fee("Beta", 0m, 2m, 0m, isConfirmed: true),
        new ToolMarketplaceFee("Steam", "Steam", "steam", new MarketplaceFeeSchedule(MarketplaceFeeModel.SteamExact, 0m, 0m, 0m, 0m), CheckedOn, "https://example.test/", true),
        Fee("Unknown", null, null, null, isConfirmed: false));

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task The_page_opens_with_the_best_trade_whose_fees_are_known()
    {
        var document = await host.GetAsync(PagePath);

        // Unknown asks more and Steam pays more, but the fee of the one is unknown and money cannot leave the other.
        Assert.Equal("+$8.00", document.Answer());
        Assert.Equal(["$31.20", "$39.20", "+25.6%"], document.Facts());
        Assert.NotNull(document.QuerySelector(".tool__value--gain"));
        Assert.Equal(("31.20", "40.00"), (document.FieldValue("buy-price"), document.FieldValue("sell-price")));
        Assert.Equal(["Alpha", "Beta 2% fee"], document.QuerySelectorAll(".tool-rows__line[aria-current] .tool-rows__label").Select(label => ToolPageReader.Collapse(label.TextContent)));
    }

    [Fact]
    public async Task A_profit_before_an_unknown_fee_says_so_and_has_no_colour()
    {
        var document = await host.GetAsync(PagePath + "?item=ak-47-redline&buy=alpha&sell=unknown");

        Assert.Contains("before the fee of Unknown", document.AnswerText(), StringComparison.Ordinal);
        Assert.StartsWith("+", document.Answer(), StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll(".tool__value--gain, .tool__value--loss"));
    }

    [Fact]
    public async Task Without_a_known_fee_on_both_sides_the_opening_profit_has_no_colour()
    {
        using var twoHost = CreateHost(Fee("Alpha", 0m, 2m, 1m, isConfirmed: true), Fee("Unknown", null, null, null, isConfirmed: false));

        var document = await twoHost.GetAsync(PagePath);

        Assert.NotNull(document.Answer());
        Assert.Empty(document.QuerySelectorAll(".tool__value--gain, .tool__value--loss"));
    }

    [Fact]
    public async Task Steam_proceeds_follow_the_exact_fee_and_are_wallet_balance()
    {
        var document = await host.GetAsync(PagePath + "?buy=alpha&sell=steam&buy-price=0.50&sell-price=1.00");

        Assert.Equal(["$0.50", "$0.88", "+76.0%"], document.Facts());
        Assert.Contains("Steam Wallet", document.AnswerText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("buy-price=abc", "buy-price")]
    [InlineData("sell=steam&sell-price=0.02", "sell-price")]
    public async Task A_wrong_price_marks_its_field_and_shows_no_answer(string query, string fieldName)
    {
        var document = await host.GetAsync(PagePath + "?" + query);

        Assert.Equal([fieldName], document.InvalidFields());
        Assert.Null(document.Answer());
    }

    [Fact]
    public async Task A_form_request_keeps_only_the_prices_that_were_changed() =>
        Assert.Equal(
            PagePath + "?item=ak-47-redline&buy=alpha&sell=beta&sell-price=50",
            await host.GetRedirectAsync(PagePath + "?item=ak-47-redline&buy=alpha&sell=beta&buy-price=31.20&buy-price-at=1&buy-price-was=1&sell-price=50&sell-price-at=2&sell-price-was=2"));

    [Fact]
    public async Task An_ask_far_from_the_reference_price_is_left_out()
    {
        using var jokeHost = CreateHost(Fee("Alpha", 0m, 2m, 1m, true), Fee("Beta", 0m, 2m, 1m, true), Fee("Joke", 0m, 2m, 1m, true), Fee("Ridiculous", 0m, 2m, 1m, true));

        var document = await jokeHost.GetAsync(PagePath);

        Assert.Equal("+$8.00", document.Answer());
        Assert.DoesNotContain("Joke", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_item_on_fewer_than_two_marketplaces_is_explained()
    {
        using var emptyHost = CreateHost();

        var document = await emptyHost.GetAsync(PagePath);

        Assert.Null(document.Answer());
        Assert.Contains("fewer than two marketplaces", document.AnswerText(), StringComparison.Ordinal);
    }

    private static ToolPageHost CreateHost(params ToolMarketplaceFee[] fees) => new(services =>
    {
        services.RemoveAll<IToolMarketplaceFeeProvider>();
        services.AddSingleton<IToolMarketplaceFeeProvider>(new FakeFeeProvider(fees));
        services.RemoveAll<ICalculatorPricesQuery>();
        services.AddSingleton<ICalculatorPricesQuery>(new FakePricesQuery());
        services.RemoveAll<IItemPageQuery>();
        services.AddSingleton<IItemPageQuery>(new VariantTestSupport.FakeItemPageQuery(VariantTestSupport.StandardItem()));
    });

    private static ToolMarketplaceFee Fee(string name, decimal? buyer, decimal? seller, decimal? withdrawal, bool isConfirmed) => new(
        name,
        name,
        name.ToLowerInvariant(),
        new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, buyer, seller, isConfirmed ? 0m : null, withdrawal),
        isConfirmed ? CheckedOn : null,
        isConfirmed ? "https://example.test/" : null,
        isConfirmed);

    private sealed class FakeFeeProvider(IReadOnlyList<ToolMarketplaceFee> fees) : IToolMarketplaceFeeProvider
    {
        public IReadOnlyList<ToolMarketplaceFee> GetAll() => fees;

        public ToolMarketplaceFee? FindBySlug(string slug) => fees.FirstOrDefault(fee => fee.Slug == slug);
    }

    private sealed class FakePricesQuery : ICalculatorPricesQuery
    {
        public Task<CalculatorPricesReadModel?> GetAsync(CalculatorPricesRequest request, CancellationToken cancellationToken) =>
            Task.FromResult<CalculatorPricesReadModel?>(new CalculatorPricesReadModel(
                [new CalculatorPricesVariantReadModel(7, null, "AK-47 | Redline", "ak-47-redline", "Field-Tested", "field-tested", null, null, [Ask("Alpha", 31.20m), Ask("Beta", 40m), Ask("Steam", 60m), Ask("Unknown", 45m), Ask("Joke", 900m), Ask("Ridiculous", 999_999_999m)])],
                [],
                []));

        private static CalculatorPricesMarketplaceReadModel Ask(string name, decimal amount)
        {
            var slug = name.ToLowerInvariant();
            return new(name, slug, name, new PriceReadModel(amount, "USD", name, slug, new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc)), 5);
        }
    }
}
