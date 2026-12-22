using VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DemandScoreJob;

/// <summary>The formula of search playbook section 2.4 (ING-041).</summary>
public sealed class DemandScoreFormulaTests
{
    private static readonly DemandScoreWeights Playbook = new();

    [Fact]
    public void The_score_is_the_weighted_sum_of_the_playbook()
    {
        var score = DemandScoreFormula.Calculate(1m, 0.5m, 0.25m, true, Playbook);

        // 0.40 x 1 + 0.25 x 0.5 + 0.20 x 0.25 + 0.15 x 1
        Assert.Equal(0.725m, score);
    }

    [Theory]
    [InlineData(1, 1, 1, true, 1.0)]
    [InlineData(0, 0, 0, false, 0.0)]
    [InlineData(0, 0, 0, true, 0.15)]
    [InlineData(1, 0, 0, false, 0.40)]
    [InlineData(0, 1, 0, false, 0.25)]
    [InlineData(0, 0, 1, false, 0.20)]
    public void Each_weight_counts_on_its_own(double volume, double listing, double price, bool recent, double expected)
    {
        Assert.Equal((decimal)expected, DemandScoreFormula.Calculate((decimal)volume, (decimal)listing, (decimal)price, recent, Playbook));
    }

    [Fact]
    public void The_score_has_six_decimals()
    {
        var score = DemandScoreFormula.Calculate(1m / 3m, 1m / 3m, 1m / 3m, false, Playbook);

        Assert.Equal(0.283333m, score);
    }

    [Fact]
    public void Another_set_of_weights_changes_the_score()
    {
        var weights = new DemandScoreWeights { TradingVolume = 1m, ListingCount = 0m, MedianPrice = 0m, Recency = 0m };

        Assert.Equal(0.5m, DemandScoreFormula.Calculate(0.5m, 1m, 1m, true, weights));
    }

    [Fact]
    public void Percentile_ranks_divide_the_rank_by_the_count()
    {
        var ranks = DemandScoreFormula.PercentileRanks(new Dictionary<int, decimal> { [1] = 10m, [2] = 30m, [3] = 20m, [4] = 40m });

        Assert.Equal(0.25m, ranks[1]);
        Assert.Equal(0.75m, ranks[2]);
        Assert.Equal(0.5m, ranks[3]);
        Assert.Equal(1m, ranks[4]);
    }

    [Fact]
    public void Tied_values_share_the_higher_rank()
    {
        var ranks = DemandScoreFormula.PercentileRanks(new Dictionary<int, decimal> { [1] = 5m, [2] = 5m, [3] = 7m, [4] = 1m });

        Assert.Equal(0.25m, ranks[4]);
        Assert.Equal(0.75m, ranks[1]);
        Assert.Equal(0.75m, ranks[2]);
        Assert.Equal(1m, ranks[3]);
    }

    [Fact]
    public void Only_equal_values_give_every_entry_the_top_rank()
    {
        var ranks = DemandScoreFormula.PercentileRanks(new Dictionary<int, decimal> { [1] = 0m, [2] = 0m, [3] = 0m });

        Assert.All(ranks.Values, rank => Assert.Equal(1m, rank));
    }

    [Fact]
    public void Empty_input_gives_an_empty_result()
    {
        Assert.Empty(DemandScoreFormula.PercentileRanks(new Dictionary<int, decimal>()));
    }

    [Theory]
    [InlineData("2026-10-03", true)] // exactly 90 days before 2027-01-01
    [InlineData("2026-10-02", false)] // 91 days
    [InlineData("2027-01-01", true)]
    [InlineData("2027-01-02", false)] // not released yet
    public void Recency_has_its_boundary_at_ninety_days(string releasedOn, bool expected)
    {
        var today = new DateOnly(2027, 1, 1);

        Assert.Equal(expected, DemandScoreFormula.IsRecent(DateOnly.Parse(releasedOn, System.Globalization.CultureInfo.InvariantCulture), today, 90));
    }

    [Fact]
    public void An_item_without_a_release_date_is_not_recent()
    {
        Assert.False(DemandScoreFormula.IsRecent(null, new DateOnly(2027, 1, 1), 90));
    }
}
