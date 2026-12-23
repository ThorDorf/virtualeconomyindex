using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Domain.Tests;

public sealed class ComparableCloseTests
{
    /// <summary>The first case is the market value of 23 December 2026, whose first close had counted a part of the listings.</summary>
    [Theory]
    [InlineData(226686131.75, 34613272.97, false)]
    [InlineData(108, 100, true)]
    [InlineData(108.01, 100, false)]
    [InlineData(92, 100, true)]
    [InlineData(91.99, 100, false)]
    [InlineData(100, 0, false)]
    public void ATotalIsComparedOnlyWithACloseThatCountedTheSame(double value, double previousClose, bool isComparable)
    {
        var comparable = ComparableClose.Of((decimal)value, (decimal)previousClose, 8m);

        Assert.Equal(isComparable ? (decimal)previousClose : null, comparable);
    }
}
