using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class PriceStoryTests
{
    [Theory]
    [InlineData(5, PriceStoryKind.HalfPrice, -50)]
    [InlineData(20, PriceStoryKind.TwicePrice, 100)]
    [InlineData(8.5, PriceStoryKind.Lowest, -15)]
    [InlineData(13, PriceStoryKind.Highest, 30)]
    [InlineData(5.8, PriceStoryKind.SinceWeek, -42)]
    public void APostTellsTheChangeFromTheCloseItNames(double price, PriceStoryKind expected, double change)
    {
        var story = PriceStory.Of((decimal)price, [10, 10, 10, 10, 10, 10, 12, 9, 10, 10, 10, 10, 10, 10, 10], 8)!;
        Assert.Equal((expected, (decimal)change), (story.Kind, Math.Round(story.ChangePercent, 1)));
    }

    [Fact]
    public void AStartOnADayWithAStrangePriceTellsNothing() => Assert.Null(PriceStory.Of(10, [20, 10, 10, 10, 10, 10, 10], -1));
}
