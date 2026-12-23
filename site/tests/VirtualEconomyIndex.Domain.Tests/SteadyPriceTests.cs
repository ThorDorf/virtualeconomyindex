using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Domain.Tests;

/// <summary>One careless trade never moves an index, and a real move counts from its second day.</summary>
public sealed class SteadyPriceTests
{
    [Theory]
    [InlineData(110, 100, 100, 110)] // An ordinary move counts at once.
    [InlineData(1000, 100, 102, 102)] // One careless trade does not.
    [InlineData(1, 100, 102, 100)]
    [InlineData(100, 1000, 100, 100)] // Nor does it leave a trace the day after.
    [InlineData(205, 200, 100, 205)] // A real move is confirmed by its second day.
    public void Of_AWrongPriceOfOneDay_NeverCounts(int price, int previousClose, int closeBeforePrevious, int expected) =>
        Assert.Equal(expected, SteadyPrice.Of(price, previousClose, closeBeforePrevious, 25m));
}
