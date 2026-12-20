using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Callout;

/// <summary>Markup of every Callout case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class CalloutMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "callout--information",
        "callout--warning",
        "callout--takeaways",
        "callout--with-title",
        "callout--takeaways-with-list",
        "callout--long-body",
    ];

    [Theory]
    [MemberData(nameof(CaseNamesData))]
    public async Task Every_case_renders_one_aside_with_one_icon_and_one_body(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        var aside = Assert.Single(document.Case(caseName).QuerySelectorAll("aside.callout"));
        Assert.Single(aside.QuerySelectorAll("svg.icon"));
        Assert.Single(aside.QuerySelectorAll("div.callout__body"));
        Assert.Equal("true", Assert.Single(aside.QuerySelectorAll("svg.icon")).GetAttribute("aria-hidden"));
    }

    [Fact]
    public async Task The_warning_case_shows_the_warning_word_and_the_alert_icon()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        var warning = document.Case("callout--warning");
        var title = Assert.Single(warning.QuerySelectorAll("p.callout__title"));
        Assert.Equal("Warning", title.TextContent.Trim());
        Assert.NotNull(warning.QuerySelector("aside.callout--warning"));
        Assert.Contains("#alert-triangle", warning.QuerySelector("svg.icon")!.InnerHtml);
    }

    [Fact]
    public async Task The_information_case_without_a_title_has_no_title_element()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        Assert.Empty(document.Case("callout--information").QuerySelectorAll("p.callout__title"));
        Assert.Contains("#info", document.Case("callout--information").QuerySelector("svg.icon")!.InnerHtml);
    }

    [Fact]
    public async Task The_takeaways_case_prints_the_key_takeaways_title_and_the_list_icon()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        var takeaways = document.Case("callout--takeaways");
        Assert.Equal("Key takeaways", Assert.Single(takeaways.QuerySelectorAll("p.callout__title")).TextContent.Trim());
        Assert.Contains("#list", takeaways.QuerySelector("svg.icon")!.InnerHtml);
    }

    [Fact]
    public async Task The_with_title_case_prints_the_given_title_only()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        Assert.Equal(
            "How to read a price",
            Assert.Single(document.Case("callout--with-title").QuerySelectorAll("p.callout__title")).TextContent.Trim());
    }

    [Fact]
    public async Task The_takeaways_list_case_renders_a_list_inside_the_body()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        var items = document.Case("callout--takeaways-with-list").QuerySelectorAll("div.callout__body > ul > li");
        Assert.Equal(3, items.Length);
    }

    [Fact]
    public async Task No_case_renders_a_heading_or_a_button()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "callout");

        foreach (var caseName in CaseNames)
        {
            Assert.Empty(document.Case(caseName).QuerySelectorAll("h1, h2, h3, h4, h5, h6, [role=heading], button, a"));
        }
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
