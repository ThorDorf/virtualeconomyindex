using VirtualEconomyIndex.Web.Features.Content.Markdown;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Markdown;

public sealed class ReadingTimeTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(200, 1)]
    [InlineData(201, 2)]
    [InlineData(1000, 5)]
    public void Minutes_round_up_with_a_minimum_of_one(int wordCount, int expected)
    {
        Assert.Equal(expected, ReadingTime.Minutes(wordCount));
    }
}
