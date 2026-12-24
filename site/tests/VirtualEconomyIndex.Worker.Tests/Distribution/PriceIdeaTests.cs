using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class PriceIdeaTests
{
    [Theory]
    [InlineData("81,750,000,000 gp", "81.8b gp")]
    [InlineData("13,820 gp", "13.8k gp")]
    [InlineData("1,804 gp", "1,804 gp")]
    [InlineData("999,999 gp", "1m gp")]
    [InlineData("$186.89", "$187")]
    [InlineData("$3.41", "$3.41")]
    public void APriceIsShortenedWithoutChangingIt(string price, string expected) => Assert.Equal(expected, ShortPrice.Of(price));

    [Fact]
    public void AnIdeaThatIsNoLongerTrueIsNotPosted()
    {
        var idea = new PriceIdeaOptions { MinimumTimes = 1.8m, MaximumTimes = 2.6m };
        Assert.Equal(2, PriceIdeaCheck.Times(idea, 10, 5));
        Assert.Null(PriceIdeaCheck.Times(idea, 5, 5));
        Assert.Null(PriceIdeaCheck.Times(idea, 50, 5));
        Assert.False(PriceIdeaCheck.HasSoundStart([20, 10, 10, 10, 10, 10, 10]));
    }
}
