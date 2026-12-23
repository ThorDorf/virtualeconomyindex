using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

public sealed class ItemPriceListReaderTests
{
    [Theory]
    [InlineData(2, 0)]
    [InlineData(3, 3)]
    public async Task A_list_ranks_nothing_while_too_many_of_its_items_have_no_price(int pricedItems, int expectedRows)
    {
        var game = new ItemPriceListGameOptions();
        game.Lists["raid-gear"] = new ItemPriceListDefinition();
        foreach (var number in Enumerable.Range(1, 4))
        {
            game.Lists["raid-gear"].Items.Add(new ItemPriceListItem { Name = "Item " + number });
        }

        var options = new ItemPriceListOptions { MinimumPricedItemsPercent = 75 };
        options.Games["osrs"] = game;

        var list = await new ItemPriceListReader(new FakeQuery(pricedItems), Options.Create(options)).ReadAsync("osrs", "raid-gear", CancellationToken.None);

        Assert.Equal(expectedRows, list!.Rows.Count);
    }

    private sealed class FakeQuery(int pricedItems) : IItemPriceListQuery
    {
        public Task<ItemPriceListReadModel?> GetAsync(ItemPriceListRequest request, CancellationToken cancellationToken) =>
            Task.FromResult<ItemPriceListReadModel?>(new ItemPriceListReadModel(
                20,
                "Old School RuneScape",
                new DateOnly(2026, 12, 22),
                [.. request.ItemNames.Take(pricedItems).Select(name => new ItemPriceListRowReadModel(name, null, 300m, 290m, 280m, 10m, 3000m, []))]));
    }
}
