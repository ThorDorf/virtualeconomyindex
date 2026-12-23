using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ItemGrid;

/// <summary>Markup of every ItemGrid case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class ItemGridMarkupTests
{
    [Fact]
    public async Task The_grid_is_a_labelled_list_of_cards()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-grid");

        Assert.Equal(6, document.Case("item-grid--six-items").QuerySelectorAll("ul.item-grid > li > article.item-card").Length);
        Assert.Equal(12, document.Case("item-grid--twelve-items").QuerySelectorAll("ul.item-grid > li > article.item-card").Length);
        var section = document.Case("item-grid--four-columns").QuerySelector("section.item-grid-section")!;
        Assert.Equal("item-grid-four-columns", section.GetAttribute("aria-labelledby"));
        Assert.Equal("Four columns", section.QuerySelector("h3#item-grid-four-columns")!.TextContent);
        Assert.NotNull(section.QuerySelector("ul.item-grid--four-columns"));
    }
}
