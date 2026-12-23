using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.SteamFeeCalculator;

[Trait("Category", "Integration")]
public sealed class SteamFeeCalculatorPageTests : IDisposable
{
    private const string PagePath = "/cs2/tools/steam-fee-calculator/";

    private readonly ToolPageHost host = new();

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task The_page_opens_with_an_amount_that_steam_can_charge()
    {
        using var itemHost = new ToolPageHost(services =>
        {
            services.RemoveAll<IItemPageQuery>();
            services.AddSingleton<IItemPageQuery>(new VariantTestSupport.FakeItemPageQuery(VariantTestSupport.MakeItem(
                VariantTestSupport.MakeVariant(1, "field-tested", "Field-Tested", null) with { ReferencePrice = VariantTestSupport.Price(0.45m, null) })));
        });

        var document = await itemHost.GetAsync(PagePath);

        Assert.Equal("0.43", document.FieldValue("amount"));
        Assert.Equal("$0.39", document.Answer());
        Assert.DoesNotContain("cannot charge", document.AnswerText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_lines_say_where_the_price_goes()
    {
        var document = await host.GetAsync(PagePath + "?amount=1.00");

        Assert.Equal("$0.88", document.Answer());
        Assert.Equal([("You", "$0.88"), ("Steam 5%", "$0.04"), ("Counter-Strike 2 10%", "$0.08")], document.Lines());
        Assert.Empty(document.InvalidFields());
    }

    [Fact]
    public async Task A_seller_amount_gives_the_buyer_price()
    {
        var document = await host.GetAsync(PagePath + "?mode=seller-receives&amount=25.00");

        Assert.Equal("$28.75", document.Answer());
    }

    [Theory]
    [InlineData("0.45")]
    [InlineData("0,45")]
    public async Task An_unreachable_buyer_price_shows_the_nearest_one(string amount)
    {
        var document = await host.GetAsync(PagePath + "?amount=" + amount);

        Assert.Equal("$0.39", document.Answer());
        Assert.Contains("cannot charge exactly $0.45. The nearest price below is $0.43", document.AnswerText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("?amount=3590", "1800.00", "$1,565.22")]
    [InlineData("?mode=seller-receives&amount=3590", "1565.22", "$1,800.00")]
    public async Task No_price_is_above_the_highest_one_of_steam(string query, string shown, string answer)
    {
        var document = await host.GetAsync(PagePath + query);

        Assert.Equal(shown, document.FieldValue("amount"));
        Assert.Equal(answer, document.Answer());
        Assert.Contains("Steam allows no price above $1,800.00.", document.AnswerText(), StringComparison.Ordinal);
        var slider = document.QuerySelector("#amount-at")!;
        Assert.Equal(slider.GetAttribute("max"), slider.GetAttribute("value"));
    }

    [Fact]
    public async Task A_form_request_leads_to_the_short_address() =>
        Assert.Equal(PagePath + "?amount=0.03", await host.GetRedirectAsync(PagePath + "?amount=1.00&amount-at=0&amount-was=67"));

    [Theory]
    [InlineData("0.02")]
    [InlineData("abc")]
    [InlineData("")]
    public async Task A_wrong_amount_marks_its_field_and_shows_no_answer(string amount)
    {
        var document = await host.GetAsync(PagePath + "?amount=" + amount);

        Assert.Equal(["amount"], document.InvalidFields());
        Assert.Null(document.Answer());
        Assert.NotEmpty(document.QuerySelectorAll(".tool__errors li"));
    }

    [Fact]
    public async Task Another_game_has_no_such_tool() =>
        Assert.Equal(HttpStatusCode.NotFound, await host.GetStatusAsync("/rust/tools/steam-fee-calculator/"));
}
