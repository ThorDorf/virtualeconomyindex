using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class ListSortTests
{
    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("released", "descending", "SortReleased"),
        new("price", "descending", "SortPrice"),
    ];

    [Theory]
    [InlineData("", "released")]
    [InlineData("?sort=price", "price")]
    [InlineData("?sort=price&direction=descending&columns=all", "price")]
    public void A_request_names_one_offered_order(string query, string expected) =>
        Assert.Equal(expected, Parse(query)!.Current.Sort);

    [Theory]
    [InlineData("?sort=name")]
    [InlineData("?sort=price&direction=ascending")]
    [InlineData("?sort=price&sort=released")]
    [InlineData("?columns=some")]
    public void Any_other_value_is_refused(string query) => Assert.Null(Parse(query));

    [Fact]
    public void The_default_order_is_the_bare_path_and_columns_is_kept()
    {
        Assert.Equal("/list/", Parse("")!.BuildPath("/list/", Choices[0]));
        Assert.Equal("/list/?columns=all&direction=descending&sort=price", Parse("?columns=all")!.BuildPath("/list/", Choices[1]));
    }

    private static ListSort? Parse(string query) =>
        ListSort.Parse(new QueryCollection(QueryHelpers.ParseQuery(query)), Choices);
}
