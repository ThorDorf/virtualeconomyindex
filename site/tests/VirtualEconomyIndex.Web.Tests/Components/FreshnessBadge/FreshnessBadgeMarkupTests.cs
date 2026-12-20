using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.FreshnessBadge;

/// <summary>Markup of every FreshnessBadge case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class FreshnessBadgeMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "freshness-badge--fresh",
        "freshness-badge--fresh-without-time",
        "freshness-badge--ageing",
        "freshness-badge--ageing-without-time",
        "freshness-badge--stale",
        "freshness-badge--stale-without-time",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Theory]
    [InlineData("freshness-badge--fresh", "fresh")]
    [InlineData("freshness-badge--fresh-without-time", "fresh")]
    [InlineData("freshness-badge--ageing", "ageing")]
    [InlineData("freshness-badge--ageing-without-time", "ageing")]
    [InlineData("freshness-badge--stale", "stale")]
    [InlineData("freshness-badge--stale-without-time", "stale")]
    public async Task Each_case_has_one_badge_with_its_level_modifier_and_a_hidden_dot(string caseName, string level)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var badge = Assert.Single(document.Case(caseName).QuerySelectorAll("span.freshness-badge"));

        Assert.True(badge.ClassList.Contains("freshness-badge--" + level));
        var dot = Assert.Single(badge.QuerySelectorAll("span.freshness-badge__dot"));
        Assert.Equal("true", dot.GetAttribute("aria-hidden"));
        Assert.Empty(dot.TextContent);
    }

    [Theory]
    [InlineData("freshness-badge--fresh", "2026-12-16T14:01:00Z", "4 minutes ago")]
    [InlineData("freshness-badge--ageing", "2026-12-16T13:40:00Z", "25 minutes ago")]
    [InlineData("freshness-badge--stale", "2026-12-14T14:05:00Z", "2 days ago")]
    public async Task Levels_with_time_print_the_relative_time_in_a_time_element(string caseName, string datetime, string text)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var time = Assert.Single(document.Case(caseName).QuerySelectorAll("time.relative-time"));

        Assert.Equal(datetime, time.GetAttribute("datetime"));
        Assert.Equal(text, time.TextContent.Trim());
        Assert.Equal("relative-time", time.GetAttribute("data-enhance"));
    }

    [Theory]
    [InlineData("freshness-badge--fresh-without-time", "Fresh")]
    [InlineData("freshness-badge--ageing-without-time", "Ageing")]
    public async Task Fresh_and_ageing_without_time_print_a_visually_hidden_word_and_no_time(string caseName, string word)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var caseElement = document.Case(caseName);

        Assert.Empty(caseElement.QuerySelectorAll("time"));
        Assert.Null(caseElement.QuerySelector("span.freshness-badge__label"));
        var hidden = Assert.Single(caseElement.QuerySelectorAll("span.visually-hidden"));
        Assert.Equal(word, hidden.TextContent);
    }

    [Fact]
    public async Task Stale_shows_the_visible_word_Stale_before_the_relative_time()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var caseElement = document.Case("freshness-badge--stale");

        var label = caseElement.QuerySelector("span.freshness-badge__label");
        Assert.Equal("Stale", label?.TextContent);
        Assert.Equal("time", label?.NextElementSibling?.LocalName);
        Assert.Empty(caseElement.QuerySelectorAll("span.visually-hidden"));
    }

    [Fact]
    public async Task Stale_without_time_still_shows_the_visible_word_Stale_and_no_time()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var caseElement = document.Case("freshness-badge--stale-without-time");

        Assert.Equal("Stale", caseElement.QuerySelector("span.freshness-badge__label")?.TextContent);
        Assert.Empty(caseElement.QuerySelectorAll("time"));
        Assert.Empty(caseElement.QuerySelectorAll("span.visually-hidden"));
    }

    [Theory]
    [InlineData("freshness-badge--fresh")]
    [InlineData("freshness-badge--fresh-without-time")]
    public async Task Fresh_cases_carry_the_change_palette_marker(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var caseElement = document.Case(caseName);
        var marked = caseElement.HasAttribute("data-style-guide-palette") ? caseElement : caseElement.Closest("[data-style-guide-palette]");

        Assert.Equal("change", marked?.GetAttribute("data-style-guide-palette"));
    }
}
