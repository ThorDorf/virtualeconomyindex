using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MoversJob;

/// <summary><see cref="MoverCandidate"/> with Old School RuneScape prices of 23 December 2026: one joke trade never makes a rise or a fall.</summary>
public sealed class MoverCandidateTests
{
    private static readonly MoversRules Rules = new(1_000m, 1, 40, 20_000_000m, new MoversSteadyPriceOptions { ConfirmedByBuyOrdersAbovePercent = 25 });

    [Theory]
    [InlineData(50_000, 270, 339, 2_736, false)] // Unfinished potion: one trade at 50,000.
    [InlineData(24_000, 1_145, 10_000, 2_355, false)] // Cave goblin wire: a few trades.
    [InlineData(146_939, 65_495, 85_617, 481, false)] // Granite legs: traded enough, but the buy orders stayed behind.
    [InlineData(3_153_415, 2_160_647, 3_074_068, 282, true)] // Ring of endurance: a real rise.
    [InlineData(1_271, 1_113, 1_100, 51_842, true)] // A small rise needs no buy orders.
    [InlineData(1_313, 2_233, 1_307, 183_004, true)] // Summer pie: a real fall.
    [InlineData(1_000, 65_495, 60_000, 50_000, false)] // One sale far below the buy orders.
    [InlineData(3_153_415, 2_160_647, null, 282, false)]
    public void Only_a_real_move_counts(int price, int previousPrice, int? highestBuyOrderPrice, int unitsTradedPerDay, bool counts)
    {
        var change = ((decimal)price / previousPrice - 1m) * 100m;
        var held = new MoverPriceRange(price, price);
        var before = new MoverPriceRange(previousPrice, previousPrice);
        var candidate = new MoverCandidate(20, 7, price, null, change, null, new MoverPriceRanges(7, held, before, before, before), Rules, highestBuyOrderPrice, unitsTradedPerDay);

        Assert.Equal(counts ? change : null, candidate.ChangeFor(MoversWindowKeys.Days7));
    }
}
