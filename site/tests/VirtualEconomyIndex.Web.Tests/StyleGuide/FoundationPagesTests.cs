using System.Net;
using AngleSharp;
using AngleSharp.Dom;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

public sealed class FoundationPagesTests
{
    private static readonly string[] TokenCases =
    [
        "tokens--colours", "tokens--type-scale", "tokens--spacing", "tokens--radius-and-shadow",
        "tokens--series-palette", "tokens--rarity", "tokens--change-palette",
    ];

    private static readonly string[] ExpectedTokens =
    [
        "--color-canvas", "--color-ink", "--color-gain-tint", "--color-series-6", "--color-rarity-covert",
        "--color-quality-souvenir", "--text-display", "--radius-full", "--shadow-overlay",
    ];

    private static readonly string[] ChangePaletteTokens = ["--color-gain", "--color-gain-tint", "--color-loss", "--color-loss-tint"];

    private static readonly string[] Modes = ["house", "network"];

    private static readonly string[] SpacingSteps = ["1", "2", "3", "4", "6", "8", "12", "16"];

    [Theory]
    [InlineData("/style-guide/tokens/")]
    [InlineData("/style-guide/layout/")]
    [InlineData("/style-guide/layout/?advertising=house")]
    public async Task The_foundation_pages_answer_404_when_the_style_guide_is_disabled(string path)
    {
        using var factory = new StyleGuideApplicationFactory(enabled: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/style-guide/tokens/")]
    [InlineData("/style-guide/layout/")]
    public async Task The_foundation_pages_answer_200_and_ask_for_noindex_nofollow(string path)
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, path);

        Assert.Equal("noindex, nofollow", document.QuerySelector("meta[name=robots]")?.GetAttribute("content"));
        Assert.Single(document.QuerySelectorAll("h1"));
    }

    [Fact]
    public async Task The_tokens_page_has_every_case_and_every_colour_token_of_the_token_files()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/tokens/");

        var cases = document.QuerySelectorAll("section[data-style-guide-case]").Select(found => found.GetAttribute("data-style-guide-case")!).ToArray();
        Assert.Equal(TokenCases, cases);
        var tokens = document.QuerySelectorAll("tr[data-token], li[data-token]").Select(found => found.GetAttribute("data-token")!).ToHashSet(StringComparer.Ordinal);
        foreach (var expected in ExpectedTokens)
        {
            Assert.Contains(expected, tokens);
        }
    }

    [Fact]
    public async Task The_colours_case_shows_value_and_contrast_against_the_four_layers_in_both_themes()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/tokens/");

        var row = document.QuerySelector("tr[data-token='--color-ink-muted']")!;
        Assert.Equal("#8b96a3", row.QuerySelectorAll("td")[2].TextContent);
        Assert.Equal("6.30 / 5.76 / 5.25 / 4.55", row.QuerySelector("[data-contrast=dark]")!.TextContent);
        Assert.Equal("5.60 / 6.01 / 5.30 / 4.89", row.QuerySelector("[data-contrast=light]")!.TextContent);
    }

    [Fact]
    public async Task Only_the_change_palette_case_is_marked_for_the_blue_orange_palette()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/tokens/");

        var marked = document.QuerySelectorAll("[data-style-guide-palette=change]");
        var stage = Assert.Single(marked);
        Assert.Equal("tokens--change-palette", stage.Closest("section[data-style-guide-case]")!.GetAttribute("data-style-guide-case"));
        Assert.Equal(
            ChangePaletteTokens,
            stage.QuerySelectorAll("li[data-token]").Select(item => item.GetAttribute("data-token")!).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task The_spacing_case_lists_the_eight_steps_with_their_pixel_size()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/tokens/");

        var steps = document.QuerySelectorAll("[data-spacing-step]").ToArray();
        Assert.Equal(SpacingSteps, steps.Select(step => step.GetAttribute("data-spacing-step")!).ToArray());
        Assert.Contains("16 × spacing = 64 px", steps[^1].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_layout_page_has_a_breadcrumb_a_page_header_two_page_sections_and_a_rail()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/layout/");

        var main = document.QuerySelector("main#main")!;
        Assert.NotNull(main.QuerySelector("nav.breadcrumb"));
        Assert.NotNull(main.QuerySelector("header.page-header h1"));
        Assert.Equal(2, main.QuerySelectorAll("section.page-section[aria-labelledby] > h2").Length);
        Assert.NotNull(document.QuerySelector("div.page.page--with-rail > aside.page__rail"));
    }

    [Fact]
    public async Task The_layout_page_has_a_case_for_the_header_the_footer_and_each_slot_in_each_mode()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/layout/");

        var cases = document.QuerySelectorAll("section[data-style-guide-case]").Select(found => found.GetAttribute("data-style-guide-case")!).ToArray();
        string[] slots = ["leaderboard", "rail", "in-content", "after-content", "anchor"];
        var expected = new List<string> { "layout--header", "layout--footer", "layout--slots-none" };
        expected.AddRange(Modes.SelectMany(mode => slots.Select(slot => $"layout--slot-{slot}-{mode}")));
        Assert.Equal(expected.Order(StringComparer.Ordinal).ToArray(), cases.Order(StringComparer.Ordinal).ToArray());
        Assert.NotNull(Case(document, "layout--header").QuerySelector("header.site-header"));
        Assert.NotNull(Case(document, "layout--footer").QuerySelector("footer.site-footer"));
    }

    [Fact]
    public async Task Each_slot_case_shows_the_mode_of_its_name()
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/layout/");

        var house = Case(document, "layout--slot-in-content-house");
        Assert.False(house.QuerySelector(".advertising-slot__promotion")!.HasAttribute("hidden"));
        Assert.Equal("From Virtual Economy Index", house.QuerySelector(".advertising-slot__label")!.TextContent);
        var network = Case(document, "layout--slot-in-content-network");
        Assert.True(network.QuerySelector(".advertising-slot__promotion")!.HasAttribute("hidden"));
        Assert.Null(Case(document, "layout--slot-anchor-house").QuerySelector("[data-advertising-slot]"));
        Assert.NotNull(Case(document, "layout--slot-anchor-network").QuerySelector("[data-advertising-slot=anchor]"));
        Assert.Null(Case(document, "layout--slots-none").QuerySelector("[data-advertising-slot]"));
    }

    [Theory]
    [InlineData("", 0, 0)]
    [InlineData("?advertising=none", 0, 0)]
    [InlineData("?advertising=house", 4, 0)]
    [InlineData("?advertising=network", 5, 5)]
    public async Task The_advertising_parameter_sets_the_mode_of_the_slots_outside_the_cases(string query, int expectedSlots, int expectedNetworkBoxes)
    {
        using var factory = new StyleGuideApplicationFactory();

        var document = await LoadAsync(factory, "/style-guide/layout/" + query);

        var slots = document.QuerySelectorAll("[data-advertising-slot]").Where(slot => slot.Closest("[data-style-guide-case]") is null).ToArray();
        Assert.Equal(expectedSlots, slots.Length);
        Assert.Equal(expectedNetworkBoxes, slots.Count(slot => slot.QuerySelector(".advertising-slot__promotion")!.HasAttribute("hidden")));
    }

    [Fact]
    public async Task An_unknown_advertising_mode_answers_404()
    {
        using var factory = new StyleGuideApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/style-guide/layout/?advertising=banner", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static IElement Case(IDocument document, string caseName) =>
        document.QuerySelector($"section[data-style-guide-case='{caseName}'] > .style-guide-case__stage")
            ?? throw new InvalidOperationException($"No style guide case '{caseName}'.");

    private static async Task<IDocument> LoadAsync(StyleGuideApplicationFactory factory, string path)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET {path} answered {(int)response.StatusCode}.");
        return await BrowsingContext.New(Configuration.Default).OpenAsync(request => request.Content(html));
    }
}
