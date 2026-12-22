using System.Net;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.SteamFeeCalculator;

[Trait("Category", "Integration")]
public sealed class SteamFeeCalculatorPageTests : IDisposable
{
    private const string PagePath = "/cs2/tools/steam-fee-calculator/";

    private readonly ToolPageHost host = new();

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task The_bare_page_shows_the_default_calculation()
    {
        var document = await host.GetAsync(PagePath);

        Assert.Equal(["$0.88"], document.ResultRow("Seller receives"));
        Assert.Equal(["$0.04"], document.ResultRow("Steam fee (5%)"));
        Assert.Equal(["$0.08"], document.ResultRow("Counter-Strike 2 fee (10%)"));
        Assert.Equal(["$1.00"], document.ResultRow("Buyer pays"));
        Assert.Empty(document.InvalidFields());
    }

    [Fact]
    public async Task A_seller_amount_gives_the_buyer_price()
    {
        var document = await host.GetAsync(PagePath + "?mode=seller-receives&amount=25.00&quantity=1");

        Assert.Equal(["$25.00"], document.ResultRow("Seller receives"));
        Assert.Equal(["$28.75"], document.ResultRow("Buyer pays"));
    }

    [Theory]
    [InlineData("0.45")]
    [InlineData("0,45")]
    public async Task An_unreachable_buyer_price_shows_the_actual_price(string amount)
    {
        var document = await host.GetAsync(PagePath + "?mode=buyer-pays&amount=" + amount);

        Assert.Equal(["$0.39"], document.ResultRow("Seller receives"));
        Assert.Equal(["$0.43"], document.ResultRow("Actual buyer price"));
        Assert.Contains("nearest price at or below $0.45 is $0.43", document.Results(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_quantity_multiplies_the_amounts_of_one_item()
    {
        var document = await host.GetAsync(PagePath + "?amount=1.00&quantity=10");

        Assert.Equal(["$0.88", "$8.80"], document.ResultRow("Seller receives"));
        Assert.Equal(["$1.00", "$10.00"], document.ResultRow("Buyer pays"));
    }

    [Theory]
    [InlineData("amount=0.02", "amount")]
    [InlineData("amount=abc", "amount")]
    [InlineData("amount=", "amount")]
    [InlineData("quantity=0", "quantity")]
    [InlineData("mode=x", "mode")]
    public async Task A_wrong_input_marks_its_field_and_shows_no_result(string query, string fieldName)
    {
        var document = await host.GetAsync(PagePath + "?" + query);

        Assert.Equal([fieldName], document.InvalidFields());
        Assert.Empty(document.QuerySelectorAll("output table"));
    }

    [Fact]
    public async Task Another_game_has_no_such_tool() =>
        Assert.Equal(HttpStatusCode.NotFound, await host.GetStatusAsync("/rust/tools/steam-fee-calculator/"));
}
