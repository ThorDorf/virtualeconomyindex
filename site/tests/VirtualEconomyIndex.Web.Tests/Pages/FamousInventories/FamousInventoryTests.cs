using VirtualEconomyIndex.Ingestion.SteamInventory;
using VirtualEconomyIndex.Web.Pages.FamousInventories;

namespace VirtualEconomyIndex.Web.Tests.Pages.FamousInventories;

/// <summary>A wrong sum here says something wrong about a person.</summary>
public sealed class FamousInventoryTests
{
    private static readonly FamousInventoriesOptions Options = new() { MaximumDayChangePercent = 40m, MinimumKnownPercent = 50m };

    [Fact]
    public void The_change_of_the_day_counts_every_piece_against_yesterdays_price()
    {
        var inventory = Create(Item("Redline", 110m, quantity: 2, change: 10m), Item("Fade", 90m, change: -10m));

        Assert.Equal(310m, inventory.Value);
        Assert.Equal(10m, decimal.Round(inventory.DayChange!.Value, 6));
    }

    [Fact]
    public void A_jump_that_is_too_large_to_be_true_is_not_counted()
    {
        var inventory = Create(Item("Redline", 110m, change: 10m), Item("Fade", 100m, change: 400m));

        Assert.Equal(10m, decimal.Round(inventory.DayChange!.Value, 6));
    }

    [Fact]
    public void Nothing_is_said_about_the_day_when_most_of_the_value_has_no_change() =>
        Assert.Null(Create(Item("Redline", 10m, change: 10m), Item("Doppler Ruby", 9000m)).DayChange);

    [Theory]
    [InlineData("nq3H5K7iZtsekLU6El-6eBi1vHY6p9v8dqQrLELQ", null)]
    [InlineData("-q3H5K7iZtsekLU6El-6eBi1vHY6p9v8dqQrLELQ", "Ruby")]
    [InlineData("short", null)]
    public void The_picture_tells_the_version(string icon, string? version) =>
        Assert.Equal(version, SteamInventoryVersions.Of(icon));

    private static FamousInventory Create(params FamousItem[] items) =>
        FamousInventory.Create(new FamousPerson { Slug = "somebody", Name = "Somebody" }, DateTime.UnixEpoch, items, Options);

    private static FamousItem Item(string title, decimal price, int quantity = 1, decimal? change = null) =>
        new(1, title, "AK-47", null, null, quantity, price, change, IsSkin: true, IsVersion: false);
}
