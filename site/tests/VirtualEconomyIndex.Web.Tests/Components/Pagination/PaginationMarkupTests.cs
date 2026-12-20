using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Pagination;

/// <summary>Markup of the pagination style guide cases (convention C6 of the DES task file).</summary>
public sealed class PaginationMarkupTests
{
    private const string BaseUrl = "/cs2/rifles/ak-47/?sort=price-ascending";

    [Theory]
    [InlineData("pagination--first-page", "Page 1 of 40")]
    [InlineData("pagination--middle-page", "Page 20 of 40")]
    [InlineData("pagination--last-page", "Page 40 of 40")]
    [InlineData("pagination--three-pages", "Page 2 of 3")]
    [InlineData("pagination--forty-pages", "Page 20 of 40")]
    public async Task Every_case_is_a_labelled_navigation_landmark_with_its_status(string caseName, string expectedStatus)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        var navigation = document.Case(caseName).QuerySelector("nav.pagination");

        Assert.NotNull(navigation);
        Assert.Equal("Pagination", navigation.GetAttribute("aria-label"));
        Assert.Equal(expectedStatus, navigation.QuerySelector("p.pagination__status")?.TextContent);
    }

    [Fact]
    public async Task Page_one_links_to_the_bare_base_url()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        var firstPage = document.Case("pagination--middle-page").QuerySelectorAll("a.pagination__link--page")
            .Single(link => link.TextContent == "1");

        Assert.Equal(BaseUrl, firstPage.GetAttribute("href"));
    }

    [Fact]
    public async Task The_first_page_has_no_previous_link_and_the_last_page_has_no_next_link()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        Assert.Null(document.Case("pagination--first-page").QuerySelector("a.pagination__link--previous"));
        Assert.NotNull(document.Case("pagination--first-page").QuerySelector("a.pagination__link--next"));
        Assert.Null(document.Case("pagination--last-page").QuerySelector("a.pagination__link--next"));
        Assert.NotNull(document.Case("pagination--last-page").QuerySelector("a.pagination__link--previous"));
    }

    [Fact]
    public async Task The_current_page_is_the_only_link_with_aria_current()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        var current = Assert.Single(document.Case("pagination--middle-page").QuerySelectorAll("a[aria-current]"));

        Assert.Equal("page", current.GetAttribute("aria-current"));
        Assert.Equal("20", current.TextContent);
    }

    [Fact]
    public async Task Skipped_numbers_are_hidden_ellipses_and_not_links()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        var ellipses = document.Case("pagination--middle-page").QuerySelectorAll("li.pagination__item--ellipsis");

        Assert.Equal(2, ellipses.Length);
        foreach (var ellipsis in ellipses)
        {
            Assert.Null(ellipsis.QuerySelector("a"));
            Assert.Equal("true", ellipsis.QuerySelector("span")?.GetAttribute("aria-hidden"));
        }
    }

    [Fact]
    public async Task A_three_page_list_has_no_ellipsis()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        Assert.Empty(document.Case("pagination--three-pages").QuerySelectorAll("li.pagination__item--ellipsis"));
    }

    [Fact]
    public async Task The_forced_hover_and_focus_cases_mark_their_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        Assert.Equal("hover", document.Case("pagination--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("pagination--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_component_has_no_script()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "pagination");

        Assert.Empty(document.Case("pagination--forty-pages").QuerySelectorAll("script"));
    }
}
