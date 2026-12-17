using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Seo.Metadata;

public sealed class AbsoluteUrlBuilderTests
{
    private static AbsoluteUrlBuilder CreateBuilder(string publicOrigin = "https://virtualeconomyindex.com") =>
        new(Options.Create(new SeoOptions { PublicOrigin = publicOrigin }));

    [Theory]
    [InlineData("/", "https://virtualeconomyindex.com/")]
    [InlineData("/cs2/items/ak-47-redline/", "https://virtualeconomyindex.com/cs2/items/ak-47-redline/")]
    [InlineData("/cs2/cases/?page=2", "https://virtualeconomyindex.com/cs2/cases/?page=2")]
    public void The_origin_is_joined_to_the_path_once(string pathAndQuery, string expected)
    {
        Assert.Equal(expected, CreateBuilder().Build(pathAndQuery));
    }

    [Fact]
    public void The_origin_comes_from_configuration()
    {
        Assert.Equal("http://localhost:5080/about/", CreateBuilder("http://localhost:5080").Build("/about/"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("cs2/")]
    [InlineData("https://example.com/")]
    public void A_path_that_does_not_start_with_a_slash_throws(string pathAndQuery)
    {
        var exception = Assert.Throws<ArgumentException>(() => CreateBuilder().Build(pathAndQuery));
        Assert.Equal("pathAndQuery", exception.ParamName);
    }
}
