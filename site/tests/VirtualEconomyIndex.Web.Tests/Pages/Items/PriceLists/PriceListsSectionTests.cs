using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PriceLists;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.PriceLists;

public sealed class PriceListsSectionTests
{
    private static readonly DateOnly LastDate = new(2026, 12, 21);

    [Fact]
    public async Task A_list_with_prices_gives_its_name_the_tiles_and_the_button()
    {
        var model = await BuildAsync((_, _) => Task.FromResult<ItemPriceListReadModel?>(List(Row("Big bones"), Row("Dragon bones"))));

        Assert.Equal("Prayer training costs", model.Heading);
        Assert.Equal("Big bones", Assert.Single(model.Items).Name);
        Assert.Equal("/osrs/prices/prayer-training/", model.StageLink!.Url);
        Assert.Equal(2, model.Lists.Count);
    }

    [Fact]
    public async Task A_list_without_prices_gives_a_neutral_heading_the_links_and_no_button()
    {
        var model = await BuildAsync((_, _) => Task.FromResult<ItemPriceListReadModel?>(List()));

        Assert.Equal("Price lists", model.Heading);
        Assert.Empty(model.Items);
        Assert.Null(model.StageLink);
        Assert.Equal(2, model.Lists.Count);
    }

    [Fact]
    public async Task A_list_that_takes_too_long_is_left_out()
    {
        var model = await BuildAsync(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return List();
        });

        Assert.Equal("Price lists", model.Heading);
        Assert.Null(model.StageLink);
    }

    [Fact]
    public async Task A_request_that_ends_and_another_error_are_not_hidden()
    {
        using var ended = new CancellationTokenSource();
        await ended.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => BuildAsync((_, cancellationToken) => Task.FromCanceled<ItemPriceListReadModel?>(cancellationToken), ended.Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => BuildAsync((_, _) => throw new InvalidOperationException("No database.")));
    }

    private static async Task<PriceListsSectionModel> BuildAsync(
        Func<ItemPriceListRequest, CancellationToken, Task<ItemPriceListReadModel?>> answer, CancellationToken cancellationToken = default)
    {
        var game = new ItemPriceListGameOptions();
        game.Lists["most-traded"] = new ItemPriceListDefinition { SortOrder = 1 };
        game.Lists["prayer-training"] = new ItemPriceListDefinition { SortOrder = 2 };
        game.Lists["prayer-training"].Items.Add(new ItemPriceListItem { Name = "Dragon bones" });
        var options = new ItemPriceListOptions { ItemPageTimeLimitMilliseconds = 100 };
        options.Games["osrs"] = game;
        var section = new PriceListsSection(
            new ItemPriceListReader(new FakeQuery(answer), Options.Create(options)),
            Options.Create(options),
            Options.Create(new ItemPageOptions()),
            new VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.FakeItemPictureColour(),
            Localizer<ItemPriceListModel>(),
            Localizer<PriceListsSection>(),
            TimeProvider.System,
            NullLogger<PriceListsSection>.Instance);
        var item = StandardItem();
        item = item with { Game = new ItemPageGameReadModel(20, "osrs", "Old School RuneScape", "OSRS"), Item = item.Item with { Name = "Dragon bones" } };
        return Assert.IsType<PriceListsSectionModel>(await section.BuildModelAsync(Context(item, 2), cancellationToken));
    }

    private static ItemPriceListReadModel List(params ItemPriceListRowReadModel[] rows) => new(20, "Old School RuneScape", LastDate, rows);

    private static ItemPriceListRowReadModel Row(string name) => new(
        name, "/osrs/items/" + name.ToLowerInvariant().Replace(' ', '-') + "/", 300m, 290m, 280m, 10m, 3000m, [new(LastDate.AddDays(-1), 290m), new(LastDate, 300m)]);

    private sealed class FakeQuery(Func<ItemPriceListRequest, CancellationToken, Task<ItemPriceListReadModel?>> answer) : IItemPriceListQuery
    {
        public Task<ItemPriceListReadModel?> GetAsync(ItemPriceListRequest request, CancellationToken cancellationToken) => answer(request, cancellationToken);
    }
}
