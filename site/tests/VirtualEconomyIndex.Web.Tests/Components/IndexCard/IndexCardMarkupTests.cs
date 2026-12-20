using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.IndexCard;

/// <summary>Markup of the IndexCard style guide cases (convention C6 of the DES task file).</summary>
public sealed class IndexCardMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("index-card--gain")]
    [InlineData("index-card--loss")]
    [InlineData("index-card--neutral")]
    [InlineData("index-card--focus")]
    [InlineData("index-card--missing-change")]
    [InlineData("index-card--long-name")]
    public async Task Every_single_card_case_is_one_article_with_the_name_link_value_sparkline_and_age(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var card = Assert.Single(document.Case(caseName).QuerySelectorAll("article.index-card"));
        var link = card.QuerySelector("h3.index-card__name > a.index-card__link");
        Assert.NotNull(link);
        Assert.False(string.IsNullOrWhiteSpace(link.TextContent));
        Assert.Equal(IndexCardFixtures.Url, link.GetAttribute("href"));
        Assert.Single(card.QuerySelectorAll("p.index-card__value.numeric"));
        Assert.Single(card.QuerySelectorAll("p.index-card__change"));

        var sparkline = card.QuerySelector(".index-card__sparkline svg.sparkline");
        Assert.NotNull(sparkline);
        Assert.Equal("true", sparkline.GetAttribute("aria-hidden"));
        Assert.Equal("120", sparkline.GetAttribute("width"));
        Assert.Equal("32", sparkline.GetAttribute("height"));

        var time = card.QuerySelector("time.relative-time");
        Assert.NotNull(time);
        Assert.Equal("2026-12-16T14:02:00Z", time.GetAttribute("datetime"));
        Assert.Equal("Updated", card.QuerySelector(".relative-time__prefix")?.TextContent);
    }

    [Fact]
    public async Task The_value_prints_with_two_decimal_places_and_separators()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var value = document.Case("index-card--gain").QuerySelector("p.index-card__value")!;

        Assert.Equal("1,042.37", value.TextContent);
    }

    [Theory]
    [InlineData("index-card--gain", "index-card__change--gain", "+4.1%", "arrow-up")]
    [InlineData("index-card--loss", "index-card__change--loss", "\u22123.2%", "arrow-down")]
    public async Task Gain_and_loss_show_the_signed_percentage_an_arrow_and_the_hidden_window(
        string caseName, string modifier, string text, string arrow)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var change = document.Case(caseName).QuerySelector("p.index-card__change")!;

        Assert.Contains(modifier, change.ClassList);
        Assert.Contains("numeric", change.ClassList);
        Assert.Equal(text, change.TextContent.Replace(" in 24 hours", string.Empty, StringComparison.Ordinal));
        Assert.NotNull(change.QuerySelector("svg.icon"));
        Assert.Equal(" in 24 hours", change.QuerySelector(".visually-hidden")?.TextContent);
        Assert.Contains(arrow, change.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Neutral_shows_no_arrow_and_zero_percent()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var change = document.Case("index-card--neutral").QuerySelector("p.index-card__change")!;

        Assert.Contains("index-card__change--neutral", change.ClassList);
        Assert.Null(change.QuerySelector("svg.icon"));
        Assert.Equal("0.0% in 24 hours", change.TextContent);
    }

    [Fact]
    public async Task A_missing_change_prints_the_missing_value_without_a_direction_or_arrow()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var change = document.Case("index-card--missing-change").QuerySelector("p.index-card__change")!;

        Assert.Equal("index-card__change numeric", change.ClassName);
        Assert.Null(change.QuerySelector("svg.icon"));
        Assert.Contains("\u2014", change.TextContent, StringComparison.Ordinal);
        Assert.Contains("No data", change.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_long_name_case_uses_a_sixty_character_name()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var name = document.Case("index-card--long-name").QuerySelector("h3.index-card__name")!.TextContent;

        Assert.Equal(60, name.Length);
    }

    [Fact]
    public async Task The_focus_case_forces_the_focus_state_on_its_stage()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        Assert.Equal("focus", document.Case("index-card--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_grid_case_holds_three_cards_in_the_grid_block()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        var grid = document.Case("index-card--grid-of-three").QuerySelector(".index-card-grid")!;

        Assert.Equal(3, grid.QuerySelectorAll(":scope > article.index-card").Length);
    }

    [Theory]
    [InlineData("index-card--gain")]
    [InlineData("index-card--loss")]
    public async Task Gain_and_loss_cases_carry_the_change_palette(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "index-card");

        // The palette attribute sits on the case section, as in the sparkline entry; the stage is the element returned by Case.
        Assert.Equal("change", document.Case(caseName).ParentElement?.GetAttribute("data-style-guide-palette"));
    }
}
