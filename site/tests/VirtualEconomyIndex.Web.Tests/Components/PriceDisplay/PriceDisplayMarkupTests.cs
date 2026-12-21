using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.PriceDisplay;

/// <summary>Markup of every PriceDisplay case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class PriceDisplayMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task The_gain_case_renders_the_markup_of_section_4_1()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        var root = document.Case("price-display--gain").QuerySelector(".price-display")!;
        var value = root.QuerySelector("data.price-display__value")!;
        var change = root.QuerySelector(".price-display__change")!;

        Assert.Contains("price-display--medium", root.ClassList);
        Assert.Null(root.GetAttribute("data-state"));
        Assert.Equal("31.20", value.GetAttribute("value"));
        Assert.Equal("31.20", value.GetAttribute("data-currency-amount"));
        Assert.Contains("numeric", value.ClassList);
        Assert.Equal("$31.20", value.TextContent);
        Assert.Equal(["price-display__change", "price-display__change--gain", "numeric"], change.ClassList);
        Assert.Equal("true", change.QuerySelector("svg.icon")?.GetAttribute("aria-hidden"));
        Assert.Contains("#arrow-up", change.QuerySelector("svg.icon use")?.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal("+4.1% in 24 hours", change.TextContent);
        Assert.Equal(" in 24 hours", change.QuerySelector(".visually-hidden")?.TextContent);
    }

    [Theory]
    [InlineData("price-display--small", "price-display--small")]
    [InlineData("price-display--medium", "price-display--medium")]
    [InlineData("price-display--large", "price-display--large")]
    public async Task Each_size_has_its_modifier(string caseName, string modifier)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        Assert.Contains(modifier, document.Case(caseName).QuerySelector(".price-display")!.ClassList);
    }

    [Fact]
    public async Task Loss_has_the_down_arrow_and_its_window()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        var change = document.Case("price-display--loss").QuerySelector(".price-display__change")!;

        Assert.Contains("price-display__change--loss", change.ClassList);
        Assert.Contains("#arrow-down", change.QuerySelector("svg.icon use")?.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal(" in 7 days", change.QuerySelector(".visually-hidden")?.TextContent);
    }

    [Fact]
    public async Task Neutral_has_no_icon()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        var change = document.Case("price-display--neutral").QuerySelector(".price-display__change")!;

        Assert.Contains("price-display__change--neutral", change.ClassList);
        Assert.Null(change.QuerySelector("svg"));
        Assert.StartsWith("0.0%", change.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_missing_amount_prints_the_missing_value_and_no_data_element()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        var root = document.Case("price-display--missing-amount").QuerySelector(".price-display")!;

        Assert.Null(root.QuerySelector("data"));
        Assert.Contains("—", root.TextContent, StringComparison.Ordinal);
        Assert.Contains("No data", root.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_missing_change_prints_nothing()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        Assert.Null(document.Case("price-display--missing-change").QuerySelector(".price-display__change"));
    }

    [Fact]
    public async Task Source_and_observation_time_give_the_title()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        var value = document.Case("price-display--medium").QuerySelector("data")!;

        Assert.Equal("Skinport, 16 Dec 2026, 14:01 UTC", value.GetAttribute("title"));
        Assert.Null(document.Case("price-display--medium").QuerySelector(".freshness-badge"));
    }

    [Fact]
    public async Task A_stale_observation_sets_the_stale_state_and_a_freshness_badge_follows_the_value()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        var root = document.Case("price-display--stale").QuerySelector(".price-display")!;

        Assert.Equal("stale", root.GetAttribute("data-state"));
        var badge = root.QuerySelector("data + .freshness-badge")!;
        Assert.Contains("freshness-badge--stale", badge.ClassList);
    }

    [Theory]
    [InlineData("price-display--seven-digit-price", "$1,284,500")]
    [InlineData("price-display--sub-cent-price", "$0.004312")]
    public async Task Long_and_tiny_prices_are_formatted_by_the_formatter(string caseName, string expected)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        Assert.Equal(expected, document.Case(caseName).QuerySelector("data")!.TextContent);
    }

    [Theory]
    [InlineData("price-display--gain")]
    [InlineData("price-display--loss")]
    public async Task Gain_and_loss_carry_the_change_palette(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "price-display");

        Assert.Equal("change", document.Case(caseName).GetAttribute("data-style-guide-palette"));
    }
}
