using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.AllItems.List;
using VirtualEconomyIndex.Web.Pages.Support;
using static VirtualEconomyIndex.Web.Tests.Pages.AllItems.List.AllItemsTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.AllItems.List;

public sealed class AllItemsModelTests
{
    private static readonly AllItemsPageItemReadModel[] SampleItems =
    [
        Item("1-Shot Flashbang", "/cs2/items/1-shot-flashbang/"),
        Item("AK-47 | Redline", "/cs2/items/ak-47-redline/"),
        Item("AWP | Asiimov", "/cs2/items/awp-asiimov/"),
        Item("Glock-18 | Fade", "/cs2/items/glock-18-fade/"),
    ];

    [Fact]
    public async Task An_unknown_game_or_a_page_beyond_the_last_is_not_found()
    {
        var query = new FakeAllItemsPageQuery(null);
        var model = CreateModel(query, "page=3");

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("cs2", CancellationToken.None));
        Assert.Equal([("cs2", 3)], query.Calls);
    }

    [Theory]
    [InlineData("page=1")]
    [InlineData("page=0")]
    [InlineData("page=abc")]
    [InlineData("page=2&page=3")]
    public async Task A_malformed_page_number_is_not_found_without_a_query(string queryString)
    {
        var query = new FakeAllItemsPageQuery(Page(1, 1, 4, SampleItems));
        var model = CreateModel(query, queryString);

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("cs2", CancellationToken.None));
        Assert.Empty(query.Calls);
    }

    [Fact]
    public async Task A_page_fills_the_metadata_and_is_indexable()
    {
        var model = CreateModel(new FakeAllItemsPageQuery(Page(1, 1, 4, SampleItems)));

        var result = await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal("/cs2/all-items/", model.Metadata.CanonicalPath);
        Assert.StartsWith("All CS2 Items: Complete Price List", model.Metadata.Title, StringComparison.Ordinal);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
        Assert.Equal(WebPageTypes.AllItems, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal("cs2", model.ViewData[LayoutViewDataKeys.CurrentGameSlug]);
        Assert.Equal(["catalogue:1", "game:1", "prices:1"], model.Metadata.CacheTags.Order());
        Assert.Equal(
            [("Home", "/"), ("Counter-Strike 2", "/cs2/"), ("All items", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.Equal("ItemList", Assert.Single(model.Metadata.StructuredData)["@type"]!.GetValue<string>());
        Assert.Equal(ModifiedAtUtc, model.Metadata.ContentModifiedAtUtc);
    }

    [Fact]
    public async Task The_texts_name_the_game_of_the_page()
    {
        var page = Page(1, 1, 4, SampleItems);
        var model = CreateModel(new FakeAllItemsPageQuery(page with { Game = page.Game with { Slug = "poe", Name = "Path of Exile", ShortName = "PoE" } }));

        await model.OnGetAsync("poe", CancellationToken.None);

        Assert.StartsWith("All Path of Exile Items: Complete Price List", model.Metadata.Title, StringComparison.Ordinal);
        Assert.StartsWith("Every Path of Exile item with a price page", model.Metadata.Description, StringComparison.Ordinal);
        Assert.Equal("All Path of Exile items", model.GameText("Heading"));
    }

    [Fact]
    public async Task A_later_page_is_self_canonical_and_has_the_page_suffix()
    {
        var model = CreateModel(new FakeAllItemsPageQuery(Page(2, 3, 1200, SampleItems)), "page=2");

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal("/cs2/all-items/?page=2", model.Metadata.CanonicalPath);
        Assert.Contains("- Page 2", model.Metadata.Title, StringComparison.Ordinal);
        Assert.Equal("/cs2/all-items/", model.BarePath);
        Assert.Equal(500, model.PageSize);
        Assert.Equal(501, Assert.Single(model.Metadata.StructuredData)["firstPosition"]!.GetValue<int>());
    }

    [Fact]
    public async Task The_links_are_grouped_under_one_heading_per_first_letter()
    {
        var model = CreateModel(new FakeAllItemsPageQuery(Page(1, 1, 4, SampleItems)));

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal(["#", "A", "G"], model.Groups.Select(group => group.Letter));
        Assert.Equal(["letter-other", "letter-a", "letter-g"], model.Groups.Select(group => group.AnchorIdentifier));
        Assert.Equal(
            ["AK-47 | Redline", "AWP | Asiimov"],
            model.Groups.Single(group => group.Letter == "A").Items.Select(item => item.Name));
    }

    [Fact]
    public async Task An_empty_game_shows_zero_items_and_no_groups()
    {
        var model = CreateModel(new FakeAllItemsPageQuery(Page(1, 1, 0)));

        var result = await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Empty(model.Groups);
        Assert.Contains("0 items", model.TotalCountText, StringComparison.Ordinal);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
    }

    [Fact]
    public void The_page_size_defaults_to_500_links()
    {
        Assert.Equal(500, new AllItemsListOptions().PageSize);
    }

    [Fact]
    public async Task Another_game_is_named_in_its_own_words()
    {
        var page = AllItemsTestSupport.Page(1, 1, 0) with { Game = new AllItemsPageGameReadModel(21, "mtg", "Magic: The Gathering", "Magic") };
        var model = AllItemsTestSupport.CreateModel(new FakeAllItemsPageQuery(page));

        await model.OnGetAsync("mtg", CancellationToken.None);

        Assert.Equal("All Magic: The Gathering cards", model.TextOf("Heading"));
        Assert.DoesNotContain("CS2", model.Metadata.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("Counter-Strike", model.Metadata.Description, StringComparison.Ordinal);
    }
}
