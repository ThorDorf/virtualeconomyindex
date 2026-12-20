using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.RarityBadge;

/// <summary>Markup of every RarityBadge case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class RarityBadgeMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "rarity-badge--consumer",
        "rarity-badge--industrial",
        "rarity-badge--milspec",
        "rarity-badge--restricted",
        "rarity-badge--classified",
        "rarity-badge--covert",
        "rarity-badge--extraordinary",
        "rarity-badge--stattrak",
        "rarity-badge--souvenir",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "rarity-badge");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Fact]
    public async Task The_only_style_attribute_sets_the_swatch_custom_property_to_a_rarity_token()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "rarity-badge");

        var styled = document.Case("rarity-badge--covert").QuerySelectorAll("[style]");

        Assert.Single(styled);
        Assert.Equal("--swatch: var(--color-rarity-covert)", styled[0].GetAttribute("style"));
    }

    [Fact]
    public async Task The_swatch_is_hidden_from_assistive_technology_and_the_label_is_the_grade_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "rarity-badge");

        var badge = document.Case("rarity-badge--classified").QuerySelector("span.rarity-badge");
        var swatch = badge?.QuerySelector("span.rarity-badge__swatch");

        Assert.Equal("true", swatch?.GetAttribute("aria-hidden"));
        Assert.Equal("Classified", badge?.TextContent.Trim());
    }

    [Theory]
    [InlineData("rarity-badge--stattrak", "--color-quality-stattrak", "StatTrak")]
    [InlineData("rarity-badge--souvenir", "--color-quality-souvenir", "Souvenir")]
    public async Task A_quality_adds_a_second_swatch_and_its_label_inside_the_same_badge(string caseName, string token, string label)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "rarity-badge");

        var badge = document.Case(caseName).QuerySelector("span.rarity-badge");
        var swatches = badge?.QuerySelectorAll("span.rarity-badge__swatch");
        var quality = badge?.QuerySelector("span.rarity-badge__quality");

        Assert.Equal(2, swatches?.Length);
        Assert.Equal($"--swatch: var({token})", swatches?[1].GetAttribute("style"));
        Assert.Equal(label, quality?.TextContent);
    }

    [Fact]
    public async Task Every_grade_case_has_one_swatch_and_no_quality_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "rarity-badge");

        foreach (var grade in RarityBadgeFixtures.Grades)
        {
            var caseName = "rarity-badge--" + grade.ToString().ToLowerInvariant();
            var badge = document.Case(caseName).QuerySelector("span.rarity-badge");

            Assert.Single(badge!.QuerySelectorAll("span.rarity-badge__swatch"));
            Assert.Null(badge.QuerySelector("span.rarity-badge__quality"));
        }
    }
}
