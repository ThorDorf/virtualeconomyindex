using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Badge;

/// <summary>Markup of every Badge case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class BadgeMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "badge--default",
        "badge--neutral",
        "badge--gain",
        "badge--loss",
        "badge--warning",
        "badge--accent",
        "badge--long-text",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "badge");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Theory]
    [InlineData("badge--default", "badge--neutral", "Lowest")]
    [InlineData("badge--neutral", "badge--neutral", "Lowest")]
    [InlineData("badge--gain", "badge--gain", "New")]
    [InlineData("badge--loss", "badge--loss", "Sponsored")]
    [InlineData("badge--warning", "badge--warning", "Low confidence")]
    [InlineData("badge--accent", "badge--accent", "Plus")]
    public async Task Each_variant_case_renders_one_span_with_its_variant_class_and_text(string caseName, string modifier, string text)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "badge");

        var badges = document.Case(caseName).QuerySelectorAll("span.badge");

        var badge = Assert.Single(badges);
        Assert.Equal("SPAN", badge.TagName);
        Assert.True(badge.ClassList.Contains(modifier));
        Assert.Equal(text, badge.TextContent);
    }

    [Fact]
    public async Task The_badge_carries_no_script_hook_and_no_interactive_markup()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "badge");

        foreach (var caseName in CaseNames)
        {
            var caseElement = document.Case(caseName);
            Assert.Empty(caseElement.QuerySelectorAll("[data-enhance]"));
            Assert.Empty(caseElement.QuerySelectorAll("a, button, input"));
        }
    }

    [Fact]
    public async Task The_long_text_case_keeps_the_full_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "badge");

        var badge = document.Case("badge--long-text").QuerySelector("span.badge");

        Assert.Equal(BadgeFixtures.LongText, badge?.TextContent);
    }
}
