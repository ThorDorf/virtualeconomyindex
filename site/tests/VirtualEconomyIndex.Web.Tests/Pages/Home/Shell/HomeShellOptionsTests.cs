using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

public sealed class HomeShellOptionsTests
{
    [Fact]
    public void The_defaults_are_six_tools_of_cs2_and_three_articles_and_are_valid()
    {
        var options = new HomeShellOptions();

        Assert.Equal("cs2", options.ToolsGameSlug);
        Assert.Equal(6, options.ToolLinkCount);
        Assert.Equal(3, options.LatestArticleCount);
        Assert.Equal(6, options.ValuableItemCount);
        Assert.Equal(30, options.ItemOfTheDayCandidateCount);
        Assert.Equal(90, options.ItemOfTheDayHistoryDays);
        Assert.Equal(4, options.MoverCount);
        Assert.True(Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true));
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(6, 0)]
    public void A_count_below_one_is_invalid(int toolLinkCount, int latestArticleCount)
    {
        var options = new HomeShellOptions { ToolLinkCount = toolLinkCount, LatestArticleCount = latestArticleCount };

        Assert.False(Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true));
    }
}
