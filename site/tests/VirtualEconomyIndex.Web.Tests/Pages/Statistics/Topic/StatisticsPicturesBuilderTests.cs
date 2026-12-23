using VirtualEconomyIndex.Web.Pages.Statistics.Topic;

namespace VirtualEconomyIndex.Web.Tests.Pages.Statistics.Topic;

public sealed class StatisticsPicturesBuilderTests
{
    [Theory]
    [InlineData("8% (6% on high-value items, 2% on private sales)", 8)]
    [InlineData("6%, or 2% with the Waxpeer app", 6)]
    [InlineData("2.5%", 2.5)]
    public void A_note_that_opens_with_the_usual_fee_gives_a_bar(string note, double percent) =>
        Assert.Equal((decimal)percent, StatisticsPicturesBuilder.UsualFee(note));

    [Theory]
    [InlineData(null)]
    [InlineData("0% to 3.9%, by method")]
    [InlineData("varies by item")]
    public void A_range_or_a_text_has_no_usual_fee(string? note) => Assert.Null(StatisticsPicturesBuilder.UsualFee(note));
}
