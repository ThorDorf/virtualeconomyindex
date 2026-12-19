using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Tests.Seo.LinkModules;

public sealed class AnchorTextRulesTests
{
    private static AnchorTextRules Rules() => new(LinkModuleTestSupport.Wrap(LinkModuleTestSupport.Options()));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("view")]
    [InlineData("Click Here")]
    [InlineData("MORE")]
    [InlineData("here")]
    [InlineData("$12.50")]
    [InlineData("1,234.56")]
    [InlineData("42")]
    public void Refuses(string text) => Assert.False(Rules().IsAcceptable(text));

    [Theory]
    [InlineData("AK-47 skins")]
    [InlineData("AK-47 | Redline")]
    [InlineData("Price here is high")]
    [InlineData("$12 deals")]
    public void Accepts(string text) => Assert.True(Rules().IsAcceptable(text));

    [Fact]
    public void Relations_are_the_playbook_values()
    {
        Assert.Equal("sponsored nofollow", LinkRelations.Affiliate);
        Assert.Equal("nofollow", LinkRelations.SortOrFilter);
    }
}
