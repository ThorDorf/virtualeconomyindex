using VirtualEconomyIndex.Web.Pages.Roblox;

namespace VirtualEconomyIndex.Web.Tests.Pages.Roblox;

public sealed class RobloxItemTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(900L, 900L)]
    [InlineData(1000L, 1000L)]
    [InlineData(1001L, null)] // A joke offer, more than ten times what it last sold for.
    [InlineData(0L, null)]
    [InlineData(null, null)]
    public void OnlyABelievableOfferIsAPrice(long? offered, long? expected)
    {
        var item = new RobloxItem(1, RobloxItemKinds.Limited, "Hat", "hat", 1, null, 100)
        {
            Sales = [new RobloxSalesMonth(2025, 1, 100)],
            Days = [new RobloxDay(new DateOnly(2026, 12, 29), 100), new RobloxDay(new DateOnly(2026, 12, 30), 500)],
        }.WithPrice(offered, Now, 10);

        Assert.Equal(expected, item.Price);
        Assert.Equal(expected ?? 500, item.Days[^1].Price);
        Assert.Equal(2, item.Days.Count);
    }
}
