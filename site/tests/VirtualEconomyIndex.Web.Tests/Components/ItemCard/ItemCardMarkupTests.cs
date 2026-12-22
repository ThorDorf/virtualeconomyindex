using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ItemCard;

/// <summary>Markup of every ItemCard case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class ItemCardMarkupTests
{
    [Fact]
    public async Task Every_case_has_one_link_a_decorative_image_and_no_style_attribute()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-card");

        foreach (var (caseName, _, entry, _) in ItemCardFixtures.Cases)
        {
            var card = document.Case("item-card--" + caseName).QuerySelector("article.item-card")!;
            Assert.Equal(entry.Name, Assert.Single(card.QuerySelectorAll("a")).TextContent);
            Assert.Empty(card.QuerySelectorAll("[style]"));
            Assert.Equal(entry.ImageKey!.Length == 0 ? null : string.Empty, card.QuerySelector("img")?.GetAttribute("alt"));
        }
    }

    [Fact]
    public async Task The_edge_has_the_class_of_the_grade_and_the_change_names_its_window()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-card");

        Assert.NotNull(document.Case("item-card--default").QuerySelector("article.item-card--rarity-classified"));
        Assert.Equal("item-card", document.Case("item-card--no-grade").QuerySelector("article")!.ClassName!.Trim());
        Assert.Contains("7 days", document.Case("item-card--gain").QuerySelector(".price-display__change--gain")!.TextContent, StringComparison.Ordinal);
    }
}
