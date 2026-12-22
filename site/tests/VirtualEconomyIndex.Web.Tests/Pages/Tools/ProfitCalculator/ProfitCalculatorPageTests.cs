using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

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
    public async Task The_bare_page_shows_the_published_worked_example()
    {
        var document = await host.GetAsync(PagePath);

        Assert.Equal(["$50.00"], document.ResultRow("Cost"));
        Assert.Equal(["$54.88"], document.ResultRow("Proceeds"));
        Assert.EndsWith("$4.88", Assert.Single(document.ResultRow("Profit")), StringComparison.Ordinal);
        Assert.Contains("9.8%", document.Results(), StringComparison.Ordinal);
        Assert.Contains("$51.03", document.Results(), StringComparison.Ordinal);
        Assert.DoesNotContain("not confirmed", document.Results(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_withdrawal_fee_counts_only_when_it_is_asked_for()
    {
        var document = await host.GetAsync(PagePath + "?buy=beta&sell=alpha&buy-price=50&sell-price=100&include-withdrawal=1");

        Assert.Equal(["$0.98"], document.ResultRow("Withdrawal fee"));
        Assert.Equal(["$97.02"], document.ResultRow("Proceeds"));
        Assert.True(document.QuerySelector("input[name=include-withdrawal]")!.HasAttribute("checked"));
    }

    [Fact]
    public async Task Steam_proceeds_follow_the_exact_fee_and_are_wallet_balance()
    {
        var document = await host.GetAsync(PagePath + "?buy=alpha&sell=steam&buy-price=0.50&sell-price=1.00&quantity=3");

        Assert.Equal(["$0.88", "$2.64"], document.ResultRow("Proceeds"));
        Assert.Contains("Steam Wallet balance", document.Results(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_marketplace_without_confirmed_fees_is_named()
    {
        var document = await host.GetAsync(PagePath + "?buy=alpha&sell=unknown&buy-price=1&sell-price=2");

        Assert.Contains("We have not confirmed the fees of Unknown yet", document.Results(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("buy=nowhere", "buy")]
    [InlineData("sell=nowhere", "sell")]
    [InlineData("buy-price=abc", "buy-price")]
    [InlineData("sell-price=", "sell-price")]
    [InlineData("sell=steam&sell-price=0.02", "sell-price")]
    [InlineData("quantity=0", "quantity")]
    [InlineData("item=not-an-item&buy-price=1&sell-price=2", "item")]
    public async Task A_wrong_input_marks_its_field_and_shows_no_result(string query, string fieldName)
    {
        var document = await host.GetAsync(PagePath + "?" + query);

        Assert.Equal([fieldName], document.InvalidFields());
        Assert.Empty(document.QuerySelectorAll("output table"));
    }

    [Fact]
    public async Task An_item_typed_by_name_fills_the_empty_prices()
    {
        var document = await host.GetAsync(PagePath + "?buy=alpha&sell=beta&item=AK-47+%7C+Redline&buy-price=&sell-price=");

        Assert.Equal("31.20", document.FieldValue("buy-price"));
        Assert.Equal("40.00", document.FieldValue("sell-price"));
        Assert.Equal(["$39.20"], document.ResultRow("Proceeds"));
        Assert.Contains("AK-47 | Redline, Field-Tested", document.Results(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_item_without_a_price_on_the_marketplace_asks_for_one()
    {
        var document = await host.GetAsync(PagePath + "?buy=alpha&sell=steam&item=ak-47-redline&buy-price=&sell-price=");

        Assert.Equal(["sell-price"], document.InvalidFields());
        Assert.Contains("No current price on Steam", document.Results(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_marketplaces_the_page_says_so()
    {
        using var emptyHost = CreateHost();

        var document = await emptyHost.GetAsync(PagePath);

        Assert.Contains("No marketplaces to compare yet", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll("output table"));
    }

    private static ToolPageHost CreateHost(params ToolMarketplaceFee[] fees) => new(services =>
    {
        services.RemoveAll<IToolMarketplaceFeeProvider>();
        services.AddSingleton<IToolMarketplaceFeeProvider>(new FakeFeeProvider(fees));
        services.RemoveAll<ICalculatorPricesQuery>();
        services.AddSingleton<ICalculatorPricesQuery>(new FakePricesQuery());
        services.RemoveAll<IItemPageQuery>();
        services.AddSingleton<IItemPageQuery>(new FakeItemPageQuery(new Dictionary<string, string> { ["ak-47-redline"] = "field-tested" }));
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
                [new CalculatorPricesVariantReadModel(7, null, "AK-47 | Redline", "ak-47-redline", "Field-Tested", "field-tested", null, null, [Ask("Alpha", 31.20m), Ask("Beta", 40m)])],
                [],
                []));

        private static CalculatorPricesMarketplaceReadModel Ask(string name, decimal amount)
        {
            var slug = name.ToLowerInvariant();
            return new(name, slug, name, new PriceReadModel(amount, "USD", name, slug, new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc)), 5);
        }
    }
}
