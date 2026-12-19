using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class PublicPageModelExtensionsTests
{
    [Fact]
    public void SetPageType_sets_the_layout_page_type()
    {
        var page = CreatePage();

        page.SetPageType(WebPageTypes.Item);

        Assert.Equal("Item", page.ViewData[LayoutViewDataKeys.PageType]);
    }

    [Fact]
    public void SetPageType_rejects_an_empty_page_type()
    {
        var page = CreatePage();

        Assert.Throws<ArgumentException>(() => page.SetPageType(" "));
    }

    [Fact]
    public void SetGame_sets_the_game_slug_and_adds_the_two_game_cache_tags()
    {
        var page = CreatePage();
        page.Metadata.CacheTags.Add("item:42");

        page.SetGame("cs2", 7);

        Assert.Equal("cs2", page.ViewData[LayoutViewDataKeys.CurrentGameSlug]);
        Assert.Equal(["game:7", "item:42", "prices:7"], page.Metadata.CacheTags.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void SetGame_twice_with_the_same_game_keeps_one_tag_of_each_kind()
    {
        var page = CreatePage();

        page.SetGame("cs2", 1);
        page.SetGame("cs2", 1);

        Assert.Equal(2, page.Metadata.CacheTags.Count);
    }

    [Fact]
    public void HideAdvertising_sets_the_layout_flag()
    {
        var page = CreatePage();
        Assert.Null(page.ViewData[LayoutViewDataKeys.HideAdvertising]);

        page.HideAdvertising();

        Assert.Equal(true, page.ViewData[LayoutViewDataKeys.HideAdvertising]);
    }

    private static TestPageModel CreatePage() => new()
    {
        PageContext = new PageContext
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        },
    };

    private sealed class TestPageModel : PublicPageModel
    {
    }
}
