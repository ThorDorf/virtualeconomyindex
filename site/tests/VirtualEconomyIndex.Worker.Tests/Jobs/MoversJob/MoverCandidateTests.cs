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

    [Theory]
    [InlineData(23_282_473, 89_558_307, 23_009_460, false)] // Drygore rapier on 25 December 2026: an odd price stood for a day and ended.
    [InlineData(3_500, 4_898, 4_703, true)] // Mechanised chinchompa: a real fall.
    [InlineData(28_000_000, 19_900_002, 20_500_000, true)] // Invoke Lord of Bones codex: a real rise, though it cost more a week before.
    [InlineData(3_743, 3_036, 4_493, false)] // Onyx bolt tips: the end of a dip is no rise.
    [InlineData(3_500, 4_898, null, false)] // Nobody knows the days before.
    public void A_day_that_starts_from_an_odd_price_does_not_count(int price, int dayBefore, int? typicalBefore, bool counts)
    {
        var change = ((decimal)price / dayBefore - 1m) * 100m;
        var before = new MoverPriceRange(dayBefore, dayBefore);
        var ranges = new MoverPriceRanges(7, new MoverPriceRange(price, price), before, null, null, typicalBefore);
        var candidate = new MoverCandidate(22, 7, price, change, null, null, ranges, new MoversRules(1_000m, 1, 40));

        Assert.Equal(counts ? change : null, candidate.ChangeFor(MoversWindowKeys.Hours24));
    }

    [Theory]
    [InlineData(41.82, 6.17, 11.00, 6.50, false)] // CZ75-Auto | Silver on 23 December 2026: called a rise of 578% while it was for sale at 11 dollars.
    [InlineData(8.54, 36.50, 8.00, 8.60, false)] // An odd price stood for a day and went away: no fall.
    [InlineData(20.00, 10.00, 18.00, 9.50, true)] // The offers follow, and the week before was as cheap: a real rise.
    [InlineData(5.00, 10.00, 4.80, 11.00, true)] // A real fall.
    [InlineData(3.74, 3.12, 2.37, 3.00, false)] // MAG-7 | Seabird: a rise of 19.9% while it was for sale below its old price.
    [InlineData(10.50, 10.00, 10.40, 9.90, true)] // A small rise that the offers follow.
    [InlineData(20.00, 10.00, 18.00, null, false)] // Nobody knows the week before.
    public void Offers_and_the_week_before_confirm_a_move(double price, double dayBefore, double lowestOffer, double? weekBefore, bool counts)
    {
        var rules = new MoversRules(1m, 3, 40, ConfirmedByOffersAbovePercent: 0);
        var change = ((decimal)price / (decimal)dayBefore - 1m) * 100m;
        var week = weekBefore is { } before ? ((decimal)price / (decimal)before - 1m) * 100m : (decimal?)null;
        var candidate = new MoverCandidate(1, 7, (decimal)price, change, week, null, Rules: rules, LowestPrice: (decimal)lowestOffer);

        Assert.Equal(counts ? change : null, candidate.ChangeFor(MoversWindowKeys.Hours24));
    }
}
