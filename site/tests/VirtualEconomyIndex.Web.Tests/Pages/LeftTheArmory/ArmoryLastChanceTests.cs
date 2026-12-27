using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.LeftTheArmory;

namespace VirtualEconomyIndex.Web.Tests.Pages.LeftTheArmory;

/// <summary>A wrong change here would be shown to everybody on the day the Armory changes.</summary>
public sealed class ArmoryLastChanceTests
{
    private static readonly ArmoryLastChanceOptions Options = new() { GameSlug = "cs2", MinimumItemsShare = 0.5, MoverCount = 1, CaseSlugs = { "fever-case" } };

    [Fact]
    public void AnItemWithoutAPriceOfThatDayIsNoChange()
    {
        var group = Assert.Single(Read(Item("spy", "one", 12, 10), Item("spy", "two", 500, null)).Groups);

        Assert.Equal(10, group.Before);
        Assert.Equal(12, group.Now);
        Assert.Equal(20, group.ChangePercent);
        Assert.Equal("/cs2/collections/spy/", group.Path);
    }

    [Fact]
    public void WithTooFewPricesOfThatDayOnlyThePriceOfNowIsShown()
    {
        var group = Assert.Single(Read(Item("spy", "one", 12, 10), Item("spy", "two", 5, null), Item("spy", "three", 3, null)).Groups);

        Assert.Null(group.ChangePercent);
        Assert.Equal(20, group.Now);
    }

    [Fact]
    public void TheLargestMoveUpOrDownComesFirstAndCheapItemsDoNotCount()
    {
        var mover = Assert.Single(Read(Item("spy", "up", 12, null, 20), Item("spy", "down", 12, null, -30), Item("fever-case", "cents", 0.04m, null, 300)).Movers);

        Assert.Equal("down", mover.Slug);
    }

    private static ArmoryLastChance Read(params CollectionItemPriceReadModel[] items) => new(new CollectionItemPricesReadModel(1, items), Options);

    private static CollectionItemPriceReadModel Item(string group, string slug, decimal price, decimal? then, decimal? change = null) =>
        new(group, group, slug, slug, null, 1, price, 5, change, then);
}
