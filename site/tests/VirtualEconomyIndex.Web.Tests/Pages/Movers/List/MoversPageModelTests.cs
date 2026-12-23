using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using static VirtualEconomyIndex.Web.Tests.Pages.Movers.List.MoversTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Movers.List;

public sealed class MoversPageModelTests
{
    [Fact]
    public async Task An_unknown_game_is_not_found()
    {
        var model = Gainers(new FakeMoversQuery(null));

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("nope", CancellationToken.None));
    }

    [Theory]
    [InlineData("?window=24-hours")]
    [InlineData("?window=1-year")]
    [InlineData("?window=")]
    [InlineData("?window=7-days&window=30-days")]
    public async Task A_window_outside_the_allowed_set_is_not_found_without_a_query(string queryString)
    {
        var query = new FakeMoversQuery(Read(MoversDirection.Gainers, Row(1)));
        var model = Gainers(query, queryString: queryString);

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("cs2", CancellationToken.None));
        Assert.Empty(query.Calls);
    }

    [Theory]
    [InlineData("", "24-hours")]
    [InlineData("?window=7-days", "7-days")]
    [InlineData("?window=30-days&utm_source=feed", "30-days")]
    public async Task Each_window_is_read_and_has_the_bare_path_as_canonical(string queryString, string windowKey)
    {
        var query = new FakeMoversQuery(Read(MoversDirection.Gainers, Row(1)));
        var model = Gainers(query, queryString: queryString);

        Assert.IsType<PageResult>(await model.OnGetAsync("cs2", CancellationToken.None));
        Assert.Equal([("cs2", windowKey, MoversDirection.Gainers)], query.Calls);
        Assert.Equal("/cs2/movers/gainers/", model.Metadata.CanonicalPath);
        Assert.Equal(
            ["/cs2/movers/gainers/", "/cs2/movers/gainers/?window=7-days", "/cs2/movers/gainers/?window=30-days"],
            model.WindowChoices.Select(choice => choice.Url));
        Assert.Equal(queryString.Contains("7-days", StringComparison.Ordinal), model.WindowChoices[1].IsCurrent);
    }

    [Fact]
    public async Task The_largest_move_opens_the_page_and_the_next_ones_follow_as_cards()
    {
        var model = Gainers(new FakeMoversQuery(Read(MoversDirection.Gainers, [.. Enumerable.Range(1, 20).Select(position => Row(position))])));

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal("+25.0%", model.Stage.Number);
        Assert.Contains("AK-47 | Redline", model.Stage.Note, StringComparison.Ordinal);
        Assert.Contains("$12.50", model.Stage.Note, StringComparison.Ordinal);
        Assert.Equal("/cs2/items/ak-47-redline/", model.Stage.ActionUrl);
        Assert.Equal(12, model.Cards.Count);
    }

    [Fact]
    public async Task The_gainers_page_fills_the_metadata()
    {
        var model = Gainers(new FakeMoversQuery(Read(MoversDirection.Gainers, Row(1), Row(2, string.Empty, string.Empty))));

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal("CS2 price gainers", model.Heading);
        Assert.StartsWith("Biggest CS2 Skin Price Gainers", model.Metadata.Title, StringComparison.Ordinal);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
        Assert.Contains("rose", model.Metadata.Description, StringComparison.Ordinal);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(CalculatedAtUtc, model.Metadata.ContentModifiedAtUtc);
        Assert.Equal(WebPageTypes.Movers, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["catalogue:1", "game:1", "prices:1"], model.Metadata.CacheTags.Order());
        Assert.Equal(
            [("Home", "/"), ("Counter-Strike 2", "/cs2/"), ("Price gainers", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.Equal("/cs2/movers/losers/", model.OppositePath);
        Assert.Equal(["/cs2/items/ak-47-redline/", "/cs2/items/ak-47-redline/"], model.Rows.Select(model.PathOf));
        Assert.Equal(["AK-47 | Redline (Field-Tested)", "AK-47 | Redline"], model.Rows.Select(model.NameOf));
        Assert.Equal(2, Assert.Single(model.Metadata.StructuredData)["numberOfItems"]!.GetValue<int>());
        Assert.Contains("$1.00", model.EligibilityText, StringComparison.Ordinal);
        Assert.Contains("At least 3 marketplaces", model.EligibilityText, StringComparison.Ordinal);
        Assert.Contains("at least 40", model.EligibilityText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_losers_page_links_back_to_the_gainers_page()
    {
        var query = new FakeMoversQuery(Read(MoversDirection.Losers, Row(1)));
        var model = Losers(query);

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal(MoversDirection.Losers, Assert.Single(query.Calls).Direction);
        Assert.Equal("/cs2/movers/losers/", model.Metadata.CanonicalPath);
        Assert.Equal("/cs2/movers/gainers/", model.OppositePath);
        Assert.Equal("CS2 price losers", model.Heading);
        Assert.Contains("fell", model.Metadata.Description, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Hidden)]
    [InlineData(IndexState.Indexable)]
    public async Task The_index_state_is_the_stored_one(IndexState state)
    {
        var model = Gainers(new FakeMoversQuery(Read(MoversDirection.Gainers, Row(1))), state);

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal(state, model.Metadata.IndexState);
    }

    [Fact]
    public async Task An_empty_list_is_a_page_without_rows_or_a_data_time()
    {
        var model = Gainers(new FakeMoversQuery(Read(MoversDirection.Gainers)));

        Assert.IsType<PageResult>(await model.OnGetAsync("cs2", CancellationToken.None));
        Assert.Empty(model.Rows);
        Assert.Empty(model.WindowChoices);
        Assert.Null(model.Metadata.ContentModifiedAtUtc);
    }

    [Theory]
    [InlineData("", "7-days", 2)]
    [InlineData("", "30-days", 1)]
    [InlineData("?window=30-days", "24-hours", 2)]
    public async Task A_window_without_a_move_shows_the_shortest_one_that_has_some(string queryString, string windowKey, int choiceCount)
    {
        var model = Gainers(new FakeMoversQuery(Read(MoversDirection.Gainers, Row(1)), windowKey), queryString: queryString);

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Single(model.Rows);
        Assert.Equal(choiceCount, model.WindowChoices.Count);
        var current = Assert.Single(model.WindowChoices, choice => choice.IsCurrent);
        Assert.Equal(windowKey == MoversWindowKeys.Hours24, !current.Url.Contains('?', StringComparison.Ordinal));
        Assert.Contains(windowKey.Replace('-', ' '), model.Stage.Note, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_game_with_a_currency_of_its_own_shows_no_dollars()
    {
        var read = Read(MoversDirection.Gainers, Row(1));
        var model = Gainers(new FakeMoversQuery(read with { Game = read.Game with { Slug = "osrs", NativeCurrencyCode = "OSRSCOINS" } }));

        await model.OnGetAsync("osrs", CancellationToken.None);

        Assert.DoesNotContain("$", model.Stage.Note, StringComparison.Ordinal);
        Assert.DoesNotContain("$", model.EligibilityText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_page_shows_no_more_rows_than_the_list_size()
    {
        var model = Gainers(new FakeMoversQuery(Read(MoversDirection.Gainers, Row(1), Row(2), Row(3))), listSize: 2);

        await model.OnGetAsync("cs2", CancellationToken.None);

        Assert.Equal([1, 2], model.Rows.Select(row => row.Position));
    }

    [Fact]
    public async Task The_footer_entries_link_both_pages_under_the_game_hub()
    {
        var entries = await FooterEntriesAsync();

        Assert.Equal(
            [("/cs2/movers/gainers/", "/cs2/", NavigationArea.Footer), ("/cs2/movers/losers/", "/cs2/", NavigationArea.Footer)],
            entries.Select(entry => (entry.Path, entry.ParentPath, entry.Area)));
        Assert.Equal("/cs2/movers/losers/", Assert.Single(await FooterEntriesAsync("/cs2/movers/gainers/")).Path);
    }

    private static async Task<IReadOnlyList<NavigationEntry>> FooterEntriesAsync(params string[] hiddenPaths) =>
        await new MoversNavigationEntryProvider(new FixedIndexStates(hiddenPaths), NullLogger<MoversNavigationEntryProvider>.Instance)
            .GetEntriesAsync(CancellationToken.None);
}
