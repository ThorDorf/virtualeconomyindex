using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolPriceScaleTests
{
    [Fact]
    public void The_slider_rises_from_three_cents_to_three_thousand_dollars()
    {
        var prices = Enumerable.Range(0, ToolPriceScale.Steps + 1).Select(ToolPriceScale.CentsAt).ToList();

        Assert.Equal((3L, 300_000L), (prices[0], prices[^1]));
        Assert.Equal(prices.Order(), prices);
        Assert.All(Enumerable.Range(0, 5).Select(quarter => quarter * 50), position => Assert.Equal(position, ToolPriceScale.PositionOf(ToolPriceScale.CentsAt(position)), 1d));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1_000_000_000, 200)]
    public void A_price_outside_the_slider_stands_at_its_end(long cents, int position) => Assert.Equal(position, ToolPriceScale.PositionOf(cents));

    [Theory]
    [InlineData("?amount=1.23", "1.23", false)]
    [InlineData("?amount=1.23&amount-at=40&amount-was=40", "1.23", true)]
    [InlineData("?amount=1.23&amount-at=0&amount-was=40", "0.03", true)]
    [InlineData("?amount=1.23&amount-at=x&amount-was=40", "1.23", true)]
    [InlineData("?other=1", null, false)]
    public void A_moved_slider_wins_over_the_text(string queryString, string? text, bool isFormRequest)
    {
        var query = new QueryCollection(QueryHelpers.ParseQuery(queryString));

        Assert.Equal(text, ToolPriceScale.Read(query, "amount"));
        Assert.Equal(isFormRequest, ToolPriceScale.IsFormRequest(query));
    }
}
