using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.AuthorBox;

/// <summary>Markup of the author box style guide cases (convention C6 of the DES task file).</summary>
public sealed class AuthorBoxMarkupTests
{
    [Theory]
    [InlineData("author-box--default")]
    [InlineData("author-box--without-portrait")]
    [InlineData("author-box--long-biography")]
    [InlineData("author-box--hover")]
    [InlineData("author-box--focus")]
    public async Task Every_case_is_one_labelled_aside_with_the_four_text_elements_and_the_profile_link(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        var aside = document.Case(caseName).QuerySelector("aside.author-box");

        Assert.NotNull(aside);
        Assert.Equal("About the author", aside.GetAttribute("aria-label"));
        Assert.Equal(AuthorBoxFixtures.Name, aside.QuerySelector("p.author-box__name")?.TextContent);
        Assert.Equal(AuthorBoxFixtures.Role, aside.QuerySelector("p.author-box__role")?.TextContent);
        Assert.NotNull(aside.QuerySelector("p.author-box__biography"));
        Assert.Equal(AuthorBoxFixtures.ProfileUrl, aside.QuerySelector("a.author-box__link")?.GetAttribute("href"));
    }

    [Theory]
    [InlineData("author-box--default")]
    [InlineData("author-box--long-biography")]
    [InlineData("author-box--hover")]
    [InlineData("author-box--focus")]
    public async Task The_portrait_is_decorative_square_lazy_and_sixty_four_pixels(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        var portrait = document.Case(caseName).QuerySelector("img.author-box__portrait");

        Assert.NotNull(portrait);
        Assert.Equal("", portrait.GetAttribute("alt"));
        Assert.Equal("64", portrait.GetAttribute("width"));
        Assert.Equal("64", portrait.GetAttribute("height"));
        Assert.Equal("lazy", portrait.GetAttribute("loading"));
        Assert.Equal("async", portrait.GetAttribute("decoding"));
    }

    [Fact]
    public async Task Without_a_portrait_url_no_image_is_rendered()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        Assert.Empty(document.Case("author-box--without-portrait").QuerySelectorAll("img"));
    }

    [Fact]
    public async Task The_profile_link_text_names_the_author_so_it_reads_out_of_context()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        var link = document.Case("author-box--default").QuerySelector("a.author-box__link");

        Assert.Equal($"More about {AuthorBoxFixtures.Name}", link?.TextContent);
    }

    [Fact]
    public async Task The_component_emits_no_script_and_no_structured_data()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        Assert.Empty(document.Case("author-box--default").QuerySelectorAll("script"));
        Assert.Empty(document.Case("author-box--default").QuerySelectorAll("[itemtype], [itemprop]"));
    }

    [Fact]
    public async Task The_forced_hover_and_focus_cases_mark_their_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        Assert.Equal("hover", document.Case("author-box--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("author-box--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_long_biography_case_holds_the_longer_text()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "author-box");

        var biography = document.Case("author-box--long-biography").QuerySelector("p.author-box__biography")?.TextContent;

        Assert.Equal(AuthorBoxFixtures.LongBiography, biography);
        Assert.True(AuthorBoxFixtures.LongBiography.Length > AuthorBoxFixtures.Biography.Length);
    }
}
