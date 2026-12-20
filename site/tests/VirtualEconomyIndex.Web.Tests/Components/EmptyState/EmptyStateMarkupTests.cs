using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.EmptyState;

/// <summary>Markup of the empty state style guide cases (convention C6 of the DES task file).</summary>
public sealed class EmptyStateMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "empty-state--default",
        "empty-state--with-action",
        "empty-state--custom-icon",
        "empty-state--inside-fixed-height-frame",
        "empty-state--long-text",
    ];

    [Theory]
    [MemberData(nameof(CaseNamesData))]
    public async Task Every_case_renders_one_empty_state_with_a_title_paragraph_and_a_text_paragraph(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        var root = Assert.Single(document.Case(caseName).QuerySelectorAll("div.empty-state"));
        var title = Assert.Single(root.QuerySelectorAll("p.empty-state__title"));
        var text = Assert.Single(root.QuerySelectorAll("p.empty-state__text"));
        Assert.False(string.IsNullOrWhiteSpace(title.TextContent));
        Assert.False(string.IsNullOrWhiteSpace(text.TextContent));
    }

    [Fact]
    public async Task The_title_is_a_paragraph_and_no_heading_is_rendered()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        foreach (var caseName in CaseNames)
        {
            Assert.Empty(document.Case(caseName).QuerySelectorAll("h1, h2, h3, h4, h5, h6, [role=heading]"));
        }
    }

    [Fact]
    public async Task The_icon_is_decorative_and_defaults_to_inbox()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        var icon = Assert.Single(document.Case("empty-state--default").QuerySelectorAll("svg.icon"));
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal("32", icon.GetAttribute("width"));
        Assert.Contains("#inbox", icon.InnerHtml);
    }

    [Fact]
    public async Task A_custom_icon_is_drawn_from_its_name()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        var icon = Assert.Single(document.Case("empty-state--custom-icon").QuerySelectorAll("svg.icon"));
        Assert.Contains("#search", icon.InnerHtml);
    }

    [Fact]
    public async Task The_default_case_has_no_button()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        Assert.Empty(document.Case("empty-state--default").QuerySelectorAll("a, button"));
    }

    [Fact]
    public async Task The_action_case_has_one_secondary_button_link_to_its_url()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        var link = Assert.Single(document.Case("empty-state--with-action").QuerySelectorAll("div.empty-state > a"));
        Assert.Equal("/cs2/", link.GetAttribute("href"));
        Assert.Equal("Browse items", link.TextContent.Trim());
        Assert.Contains("button--secondary", link.ClassList);
        Assert.Null(link.GetAttribute("button-variant"));
    }

    [Fact]
    public async Task The_fixed_height_frame_stages_a_320_pixel_frame()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        var frame = document.Case("empty-state--inside-fixed-height-frame").QuerySelector("div[style]");

        Assert.NotNull(frame);
        Assert.Contains("height: 320px", frame.GetAttribute("style"));
        Assert.NotNull(frame.QuerySelector("div.empty-state"));
    }

    [Fact]
    public async Task The_long_text_case_renders_the_long_sentence()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "empty-state");

        var text = document.Case("empty-state--long-text").QuerySelector("p.empty-state__text");

        Assert.True(text?.TextContent.Length > 200, "The long-text case must hold a sentence of more than 200 characters.");
    }

    public static TheoryData<string> CaseNamesData()
    {
        var data = new TheoryData<string>();
        foreach (var caseName in CaseNames)
        {
            data.Add(caseName);
        }

        return data;
    }
}
