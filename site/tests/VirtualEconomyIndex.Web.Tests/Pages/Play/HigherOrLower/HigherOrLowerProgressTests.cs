using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.HigherOrLower;

public sealed class HigherOrLowerProgressTests
{
    // Higher, lower, higher.
    private static readonly IReadOnlyList<HigherOrLowerItemReadModel> Items =
    [
        HigherOrLowerTestItems.Item(1, 10m), HigherOrLowerTestItems.Item(2, 20m), HigherOrLowerTestItems.Item(3, 5m), HigherOrLowerTestItems.Item(4, 8m),
    ];

    [Fact]
    public void The_start_shows_the_first_item_and_asks_for_the_second()
    {
        var progress = HigherOrLowerProgress.Create(Items, string.Empty, endsAtFirstMistake: false)!;

        Assert.Same(Items[0], progress.KnownItem);
        Assert.Same(Items[1], progress.HiddenItem);
        Assert.Null(progress.PreviousItem);
        Assert.False(progress.IsFinished);
    }

    [Fact]
    public void A_daily_round_goes_on_after_a_mistake_and_counts_the_streak_again()
    {
        var progress = HigherOrLowerProgress.Create(Items, "lh", endsAtFirstMistake: false)!;
        Assert.Equal([false, false], progress.Outcomes);
        Assert.Same(Items[3], progress.HiddenItem);

        progress = HigherOrLowerProgress.Create(Items, "hhh", endsAtFirstMistake: false)!;
        Assert.Equal([true, false, true], progress.Outcomes);
        Assert.Equal(2, progress.CorrectCount);
        Assert.Equal(1, progress.Streak);
        Assert.True(progress.IsFinished);
        Assert.Null(progress.HiddenItem);
    }

    [Fact]
    public void A_free_game_ends_at_the_first_mistake()
    {
        var progress = HigherOrLowerProgress.Create(Items, "hh", endsAtFirstMistake: true)!;

        Assert.True(progress.IsFinished);
        Assert.Null(progress.HiddenItem);
        Assert.Equal(1, progress.CorrectCount);
        Assert.Null(HigherOrLowerProgress.Create(Items, "hhh", endsAtFirstMistake: true));
    }

    [Theory]
    [InlineData("x")]
    [InlineData("H")]
    [InlineData("hlhh")]
    public void Answers_that_do_not_belong_to_the_round_are_refused(string answers)
    {
        Assert.Null(HigherOrLowerProgress.Create(Items, answers, endsAtFirstMistake: false));
    }
}
