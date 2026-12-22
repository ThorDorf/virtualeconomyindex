using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.LinkGraphJob;

public sealed class AnchorExtractorTests
{
    private const string PublicHost = "virtualeconomyindex.com";

    [Theory]
    [InlineData("/cs2/cases/", "/cs2/cases/")]
    [InlineData("/cs2/cases", "/cs2/cases/")]
    [InlineData("/cs2/rifles/?sort=price#list", "/cs2/rifles/")]
    [InlineData("../collections/", "/cs2/collections/")]
    [InlineData("https://virtualeconomyindex.com/indexes", "/indexes/")]
    [InlineData("https://VirtualEconomyIndex.com", "/")]
    [InlineData("#main-content", "/cs2/items/")]
    [InlineData(" /about/ ", "/about/")]
    [InlineData("/sitemaps/static-1.xml", "/sitemaps/static-1.xml")]
    [InlineData("/searching/", "/searching/")]
    public void AnInternalAddressIsNormalised(string address, string expectedPath)
    {
        var links = AnchorExtractor.Extract($"<a href=\"{address}\">link</a>", "/cs2/items/", PublicHost);

        Assert.Equal(expectedPath, Assert.Single(links).Key);
    }

    [Theory]
    [InlineData("mailto:contact@virtualeconomyindex.com")]
    [InlineData("tel:+4500000000")]
    [InlineData("javascript:void(0)")]
    [InlineData("/go/skinport/")]
    [InlineData("/account/sign-in/")]
    [InlineData("/account")]
    [InlineData("/search?query=redline")]
    [InlineData("https://skinport.com/market")]
    [InlineData("//elsewhere.example/page/")]
    [InlineData("https://arbitrage.virtualeconomyindex.com/")]
    public void AnAddressThatIsNotFollowedIsSkipped(string address)
    {
        Assert.Empty(AnchorExtractor.Extract($"<a href=\"{address}\">link</a>", "/cs2/items/", PublicHost));
    }

    [Fact]
    public void RepeatedLinksAreCountedPerTargetAndAnchorsWithoutAddressAreIgnored()
    {
        const string Html = "<body><a href='/a/'>1</a><a href='/a'>2</a><a href='/a/#x'>3</a><a href='/b/'>4</a><a name='c'>5</a><link href='/d/'></body>";

        var links = AnchorExtractor.Extract(Html, "/", PublicHost);

        Assert.Equal(new Dictionary<string, int> { ["/a/"] = 3, ["/b/"] = 1 }, links);
    }

    [Fact]
    public void APathLongerThanTheColumnIsSkipped()
    {
        Assert.Empty(AnchorExtractor.Extract($"<a href='/{new string('a', 300)}/'>link</a>", "/", PublicHost));
    }
}
