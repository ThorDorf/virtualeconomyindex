using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;


public sealed class InlineValueHtmlTests
{
    [Fact]
    public void A_dollar_value_has_the_invariant_amount_the_currency_attribute_and_the_title()
    {
        var html = Render(Values.Money(31.2m, "USD", "Skinport", Now.UtcDateTime.AddMinutes(-5)));

        Assert.Equal("<data value=\"31.20\" data-currency-amount=\"31.20\" title=\"Skinport, 19 Dec 2026, 11:55 UTC\">$31.20</data>", html);
    }

    [Fact]
    public void A_source_with_markup_is_encoded()
    {
        var html = Render(Values.Money(1m, "USD", "<b>\"x\"</b>", Now.UtcDateTime));

        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        Assert.Contains("&lt;b&gt;", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_market_value_is_compact()
    {
        var html = Render(Values.MarketValue(4_210_000_000m, "USD", "Source", Now.UtcDateTime));

        Assert.Contains(">" + Formatter.FormatMarketValue(4_210_000_000m) + "</data>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_price_without_a_marketplace_uses_the_reference_price_source()
    {
        Assert.Contains("title=\"Reference price, ", Render(Values.Money(Price(2m))), StringComparison.Ordinal);
    }

    [Fact]
    public void A_price_on_a_marketplace_names_the_marketplace()
    {
        var html = Render(Values.MoneyOnMarketplace(Price(2m, "Skinport")));

        Assert.EndsWith(" on Skinport", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Percentages_index_values_dates_and_counts_use_the_formatter()
    {
        Assert.Equal(System.Text.Encodings.Web.HtmlEncoder.Default.Encode(Formatter.FormatChangePercent(-2.5m)), Render(Values.ChangePercent(-2.5m)));
        Assert.Equal(Formatter.FormatSharePercent(15m), Render(Values.SharePercent(15m)));
        Assert.Equal(Formatter.FormatIndexValue(1042.3m), Render(Values.IndexValue(1042.3m)));
        Assert.Equal("1 Jan 2025", Render(Values.Date(new DateOnly(2025, 1, 1))));
        Assert.Equal("19 Dec 2026", Render(Values.Date(Now)));
        Assert.Equal(Formatter.FormatCount(12, VirtualEconomyIndex.Web.Components.Formatting.CountContext.Tile), Render(Values.Count(12)));
    }

    [Fact]
    public void The_marketplace_link_encodes_the_name_and_the_address()
    {
        var link = new VirtualEconomyIndex.Web.Features.Affiliates.Links.OutboundMarketplaceLink("/go/a?b=1&c=\"2\"", false, "noopener", null);

        var html = Render(Values.MarketplaceLink("A&B", link));

        Assert.Equal("<a href=\"/go/a?b=1&amp;c=&quot;2&quot;\" rel=\"noopener\">A&amp;B</a>", html);
    }
}
