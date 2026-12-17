using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Tests.Seo.QueryParameters;

public sealed class QueryStringWriterTests
{
    private static string Write(params (string Name, string? Value)[] parameters) =>
        QueryStringWriter.Write(parameters.Select(parameter => new KeyValuePair<string, string?>(parameter.Name, parameter.Value)));

    [Fact]
    public void Parameters_are_in_ordinal_alphabetical_order()
    {
        Assert.Equal("page=2&sort=price&window=30", Write(("window", "30"), ("sort", "price"), ("page", "2")));
        Assert.Equal("B=1&a=2", Write(("a", "2"), ("B", "1")));
    }

    [Fact]
    public void Values_and_names_are_url_encoded()
    {
        Assert.Equal("query=ak%2047%20%26%20m4", Write(("query", "ak 47 & m4")));
    }

    [Fact]
    public void Null_and_empty_values_are_skipped()
    {
        Assert.Equal("sort=price", Write(("a", null), ("b", ""), ("sort", "price")));
        Assert.Equal(string.Empty, Write(("a", null)));
    }

    [Fact]
    public void Page_one_is_skipped_and_later_pages_are_kept()
    {
        Assert.Equal("sort=price", Write(("page", "1"), ("sort", "price")));
        Assert.Equal("page=3", Write(("page", "3")));
    }
}
