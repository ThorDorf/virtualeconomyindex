using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.SearchBox;

/// <summary>Markup of the search box style guide cases (convention C6 of the DES task file).</summary>
public sealed class SearchBoxMarkupTests
{
    private static readonly string[] AllCases =
    [
        "search-box--default",
        "search-box--with-query",
        "search-box--hover",
        "search-box--focus",
        "search-box--narrow",
        "search-box--long-query",
    ];

    [Theory]
    [MemberData(nameof(CaseNames))]
    public async Task The_form_is_a_get_search_form_to_the_search_page(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        var form = document.Case(caseName).QuerySelector("form.search-box");

        Assert.NotNull(form);
        Assert.Equal("search", form.GetAttribute("role"));
        Assert.Equal("get", form.GetAttribute("method"));
        Assert.Equal("/search/", form.GetAttribute("action"));
        Assert.Equal("/search/suggestions.json", form.GetAttribute("data-suggestions-url"));
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public async Task The_input_is_labelled_and_named_q(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        var caseElement = document.Case(caseName);
        var input = caseElement.QuerySelector("form.search-box input[type='search']");

        Assert.NotNull(input);
        Assert.Equal("q", input.GetAttribute("name"));
        Assert.Equal("2", input.GetAttribute("minlength"));
        Assert.Equal("80", input.GetAttribute("maxlength"));
        Assert.Equal("off", input.GetAttribute("autocomplete"));

        var label = caseElement.QuerySelector($"label[for='{input.Id}']");
        Assert.NotNull(label);
        Assert.Contains("visually-hidden", label.ClassList);
        Assert.Equal("Search items, marketplaces and articles", label.TextContent);
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public async Task The_submit_button_has_a_label_and_a_decorative_icon(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        var button = document.Case(caseName).QuerySelector("form.search-box button[type='submit']");

        Assert.NotNull(button);
        Assert.Equal("Search", button.GetAttribute("aria-label"));
        var icon = Assert.Single(button.QuerySelectorAll("svg.icon"));
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal("20", icon.GetAttribute("width"));
    }

    [Fact]
    public async Task The_default_case_uses_the_default_input_identifier_and_no_query()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        var input = document.Case("search-box--default").QuerySelector("input[type='search']");

        Assert.NotNull(input);
        Assert.Equal("search-input", input.Id);
        Assert.False(input.HasAttribute("value"));
    }

    [Fact]
    public async Task A_query_prefills_the_input()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        var input = document.Case("search-box--with-query").QuerySelector("input[type='search']");

        Assert.Equal(SearchBoxFixtures.Query, input?.GetAttribute("value"));
    }

    [Fact]
    public async Task The_longest_example_query_is_sixty_characters()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        var value = document.Case("search-box--long-query").QuerySelector("input[type='search']")?.GetAttribute("value");

        Assert.Equal(60, value?.Length ?? 0);
    }

    [Fact]
    public async Task The_forced_hover_and_focus_cases_mark_their_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        Assert.Equal("hover", document.Case("search-box--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("search-box--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_component_declares_no_script()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-box");

        foreach (var caseName in AllCases)
        {
            Assert.Empty(document.Case(caseName).QuerySelectorAll("script"));
        }
    }

    public static IEnumerable<object[]> CaseNames() => AllCases.Select(name => new object[] { name });
}
