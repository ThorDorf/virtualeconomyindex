using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Tests.Seo.QueryParameters;

public sealed class CanonicalPathBuilderTests
{
    private const string BarePath = "/cs2/cases/";

    private static string Build(string queryString) =>
        new CanonicalPathBuilder().Build(BarePath, PageNumberParserTests.Query(queryString));

    [Theory]
    [InlineData("", "/cs2/cases/")]
    [InlineData("?page=2", "/cs2/cases/?page=2")]
    [InlineData("?page=12", "/cs2/cases/?page=12")]
    [InlineData("?page=2&sort=price", "/cs2/cases/")]
    [InlineData("?utm_source=x", "/cs2/cases/")]
    [InlineData("?page=2&utm_source=x", "/cs2/cases/")]
    [InlineData("?sort=price&direction=descending", "/cs2/cases/")]
    [InlineData("?window=30&range=90&columns=a", "/cs2/cases/")]
    [InlineData("?unknown=1", "/cs2/cases/")]
    [InlineData("?page=1", "/cs2/cases/")]
    [InlineData("?page=abc", "/cs2/cases/")]
    public void The_canonical_is_bare_unless_page_is_the_only_parameter(string queryString, string expected)
    {
        Assert.Equal(expected, Build(queryString));
    }
}
