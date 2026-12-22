using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.StatisticTile;

/// <summary>Markup of every StatisticTile case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class StatisticTileMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "statistic-tile--default",
        "statistic-tile--with-method-link",
        "statistic-tile--method-link-hover",
        "statistic-tile--method-link-focus",
        "statistic-tile--with-note",
        "statistic-tile--gain",
        "statistic-tile--loss",
        "statistic-tile--compact-value-with-title",
        "statistic-tile--missing-value",
        "statistic-tile--long-label",
        "statistic-tile--grid-of-eight",
    ];

    private static readonly string[] ForcedStates = ["hover", "focus"];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Fact]
    public async Task Every_tile_is_a_div_with_a_label_and_value_inside_a_statistic_grid()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        foreach (var caseName in CaseNames)
        {
            foreach (var tile in document.Case(caseName).QuerySelectorAll(".statistic-tile"))
            {
                Assert.Equal("DIV", tile.TagName);
                Assert.Equal("DL", tile.ParentElement?.TagName);
                Assert.Equal("statistic-grid", tile.ParentElement?.GetAttribute("class"));
                Assert.NotNull(tile.QuerySelector(":scope > dt.statistic-tile__label"));
                Assert.NotNull(tile.QuerySelector(":scope > dd.statistic-tile__value.numeric"));
            }
        }
    }

    [Fact]
    public async Task The_default_case_prints_the_label_and_value_without_title_link_or_change()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var tile = document.Case("statistic-tile--default").QuerySelector(".statistic-tile");

        Assert.Equal(StatisticTileFixtures.Label, tile?.QuerySelector(".statistic-tile__label")?.TextContent.Trim());
        var value = tile?.QuerySelector(".statistic-tile__value");
        Assert.Equal(StatisticTileFixtures.Value, value?.TextContent);
        Assert.False(value?.HasAttribute("title"));
        Assert.Empty(tile!.QuerySelectorAll("a"));
        Assert.Empty(tile.QuerySelectorAll(".statistic-tile__change"));
        Assert.Empty(tile.QuerySelectorAll(".statistic-tile__note"));
    }

    [Fact]
    public async Task The_methodology_link_is_labelled_with_the_statistic_name()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var link = document.Case("statistic-tile--with-method-link").QuerySelector("dt a.statistic-tile__method");

        Assert.NotNull(link);
        Assert.Equal(StatisticTileFixtures.MethodologyUrl, link.GetAttribute("href"));
        Assert.Equal("How we calculate 30 day high", link.GetAttribute("title"));
        Assert.Equal("30 day high", link.TextContent);
    }

    [Theory]
    [InlineData("statistic-tile--method-link-hover")]
    [InlineData("statistic-tile--method-link-focus")]
    public async Task The_forced_state_cases_mark_their_stage_and_keep_the_link(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var stage = document.Case(caseName);

        Assert.NotNull(stage.QuerySelector("a.statistic-tile__method"));
        Assert.Contains(stage.GetAttribute("data-force-state"), ForcedStates);
    }

    [Fact]
    public async Task The_note_case_prints_the_note_and_a_relative_time_of_the_observation()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var tile = document.Case("statistic-tile--with-note").QuerySelector(".statistic-tile");
        var notes = tile!.QuerySelectorAll("dd.statistic-tile__note");
        var time = tile.QuerySelector("dd.statistic-tile__note time.relative-time");

        Assert.Equal(2, notes.Length);
        Assert.Equal(StatisticTileFixtures.Note, notes[0].TextContent);
        Assert.NotNull(time);
        Assert.Equal("2026-12-16T14:01:00Z", time.GetAttribute("datetime"));
        Assert.Equal("4 minutes ago", time.TextContent.Trim());
    }

    [Theory]
    [InlineData("statistic-tile--gain", "statistic-tile__change--gain", "arrow-up", "+4.1%")]
    [InlineData("statistic-tile--loss", "statistic-tile__change--loss", "arrow-down", "\u221212.3%")]
    public async Task A_change_prints_a_signed_percentage_with_its_arrow_and_palette(string caseName, string modifier, string arrow, string text)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var stage = document.Case(caseName);
        var change = stage.QuerySelector("dd.statistic-tile__change");

        Assert.NotNull(change);
        Assert.True(change.ClassList.Contains(modifier));
        Assert.True(change.ClassList.Contains("numeric"));
        Assert.Equal(text, change.TextContent.Trim());
        Assert.EndsWith("#" + arrow, change.QuerySelector("svg use")?.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal("true", change.QuerySelector("svg")?.GetAttribute("aria-hidden"));
        Assert.Equal("change", stage.GetAttribute("data-style-guide-palette"));
    }

    [Fact]
    public async Task A_neutral_change_has_no_arrow()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var neutral = document.Case("statistic-tile--grid-of-eight").QuerySelector("dd.statistic-tile__change--neutral");

        Assert.NotNull(neutral);
        Assert.Equal("0.0%", neutral.TextContent.Trim());
        Assert.Empty(neutral.QuerySelectorAll("svg"));
    }

    [Fact]
    public async Task A_compact_value_carries_its_full_value_as_title()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var value = document.Case("statistic-tile--compact-value-with-title").QuerySelector(".statistic-tile__value");

        Assert.Equal(StatisticTileFixtures.CompactValue, value?.TextContent);
        Assert.Equal(StatisticTileFixtures.CompactFullValue, value?.GetAttribute("title"));
    }

    [Fact]
    public async Task An_empty_value_prints_the_missing_value_markup()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var value = document.Case("statistic-tile--missing-value").QuerySelector(".statistic-tile__value");

        Assert.NotNull(value?.QuerySelector(".missing-value"));
        Assert.Equal("No data", value.QuerySelector(".visually-hidden")?.TextContent);
        Assert.Equal("\u2014", value.QuerySelector(".missing-value")?.TextContent);
    }

    [Fact]
    public async Task The_long_label_case_keeps_the_full_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var label = document.Case("statistic-tile--long-label").QuerySelector(".statistic-tile__label");

        Assert.StartsWith(StatisticTileFixtures.LongLabel, label?.TextContent.Trim());
    }

    [Fact]
    public async Task The_grid_of_eight_holds_eight_tiles_in_one_statistic_grid()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        var tiles = document.Case("statistic-tile--grid-of-eight").QuerySelectorAll("dl.statistic-grid > .statistic-tile");

        Assert.Equal(StatisticTileFixtures.GridOfEight.Length, tiles.Length);
        Assert.Equal(8, tiles.Length);
    }

    [Fact]
    public async Task The_tiles_carry_no_script_hook_other_than_the_relative_time_and_only_the_methodology_link_is_interactive()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "statistic-tile");

        foreach (var caseName in CaseNames)
        {
            var stage = document.Case(caseName);
            Assert.All(stage.QuerySelectorAll("[data-enhance]"), hook => Assert.Equal("relative-time", hook.GetAttribute("data-enhance")));
            Assert.Empty(stage.QuerySelectorAll("button, input, select"));
            Assert.All(stage.QuerySelectorAll("a"), link => Assert.True(link.ClassList.Contains("statistic-tile__method")));
        }
    }
}
