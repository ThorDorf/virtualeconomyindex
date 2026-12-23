using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Coin;

/// <summary>The drawn coins beside the prices of a page in copper.</summary>
public sealed class CoinTagHelperTests
{
    private const string Gold = "<span class=\"coin coin--gold\">g</span>";
    private const string Silver = "<span class=\"coin coin--silver\">s</span>";
    private const string Copper = "<span class=\"coin coin--copper\">c</span>";

    [Theory]
    [InlineData("13g 64s 47c", "13" + Gold + " 64" + Silver + " 47" + Copper)]
    [InlineData("3,401g", "3,401" + Gold)]
    [InlineData("&#x2212;5c", "&#x2212;5" + Copper)]
    [InlineData("+5.9% in 7 days", "+5.9% in 7 days")]
    [InlineData("2.5M gold", "2.5M gold")]
    [InlineData("<a href=\"/x/5g\" title=\"5g\">5g</a>", "<a href=\"/x/5g\" title=\"5g\">5" + Gold + "</a>")]
    [InlineData("13" + Gold, "13" + Gold)]
    public async Task Every_letter_after_a_number_becomes_a_coin(string content, string expected) =>
        Assert.Equal(expected, await RenderAsync("GWCOPPER", content));

    [Theory]
    [InlineData(null)]
    [InlineData("PLATINUM")]
    public async Task Pages_in_another_currency_stay_as_they_are(string? currency) => Assert.Equal("5g", await RenderAsync(currency, "5g"));

    private static async Task<string> RenderAsync(string? currency, string content)
    {
        var helper = new CoinTagHelper(DisplayFormatterFactory.Create(pageCurrency: new PageCurrency(currency)));
        var output = new TagHelperOutput("coin-text", [], (_, _) =>
        {
            var child = new DefaultTagHelperContent();
            child.SetHtmlContent(content);
            return Task.FromResult<TagHelperContent>(child);
        });

        await helper.ProcessAsync(new TagHelperContext([], new Dictionary<object, object>(), "coin"), output);

        Assert.Null(output.TagName);
        return output.Content.IsModified ? output.Content.GetContent() : content;
    }

    private sealed record PageCurrency(string? GameCurrencyCode) : IPageCurrency;
}
