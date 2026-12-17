using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Tests.Seo.QueryParameters;

public sealed class PageNumberParserTests
{
    internal static IQueryCollection Query(string queryString) => new QueryCollection(QueryHelpers.ParseQuery(queryString));

    [Fact]
    public void A_missing_page_is_page_one()
    {
        Assert.True(PageNumberParser.TryParse(Query(""), out var pageNumber));
        Assert.Equal(1, pageNumber);
    }

    [Theory]
    [InlineData("?page=2", 2)]
    [InlineData("?page=37", 37)]
    [InlineData("?sort=price&page=5", 5)]
    public void An_integer_of_two_or_more_is_accepted(string queryString, int expected)
    {
        Assert.True(PageNumberParser.TryParse(Query(queryString), out var pageNumber));
        Assert.Equal(expected, pageNumber);
    }

    [Theory]
    [InlineData("?page=1")]
    [InlineData("?page=0")]
    [InlineData("?page=-3")]
    [InlineData("?page=abc")]
    [InlineData("?page=2.5")]
    [InlineData("?page=")]
    [InlineData("?page=02")]
    [InlineData("?page=+2")]
    [InlineData("?page=99999999999")]
    [InlineData("?page=2&page=3")]
    public void Anything_else_is_rejected(string queryString)
    {
        Assert.False(PageNumberParser.TryParse(Query(queryString), out _));
    }
}
