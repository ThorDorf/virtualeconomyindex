using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.CaseExpectedValue;

/// <summary>The page on the sample data set, whose Kilowatt Case costs $0.90.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CaseExpectedValuePageTests(DatabaseFixture database)
{
    private const string PagePath = "/cs2/tools/case-expected-value/";

    [Fact]
    public async Task The_bare_page_values_a_case_and_lists_its_contents()
    {
        var document = await GetAsync(PagePath);

        Assert.Contains("Case $0.90 + key $2.49", document.Results(), StringComparison.Ordinal);
        Assert.Contains("Expected value is a long-run average", document.Results(), StringComparison.Ordinal);
        Assert.Contains("What is in the Kilowatt Case", document.Results(), StringComparison.Ordinal);
        Assert.NotEmpty(document.QuerySelectorAll("output tbody a[href='/cs2/items/ak-47-inheritance/']"));
    }

    [Fact]
    public async Task Own_prices_and_a_quantity_change_the_result()
    {
        var document = await GetAsync(PagePath + "?case=kilowatt-case&key-price=0&quantity=10");

        Assert.Contains("Cost $0.90", document.Results(), StringComparison.Ordinal);
        Assert.Contains("Expected result for 10 openings", document.Results(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("case=no-such-case", "case")]
    [InlineData("case-price=abc", "case-price")]
    [InlineData("key-price=-1", "key-price")]
    [InlineData("quantity=0", "quantity")]
    public async Task A_wrong_input_marks_its_field_and_shows_no_result(string query, string fieldName)
    {
        var document = await GetAsync(PagePath + "?" + query);

        Assert.Equal([fieldName], document.InvalidFields());
        Assert.Empty(document.QuerySelectorAll("output table"));
    }

    private async Task<IHtmlDocument> GetAsync(string path)
    {
        using var factory = new HostingWebApplicationFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        PublicPageAssertions.AssertPublicPage(response, html, PagePath, "index, follow, max-image-preview:large", "public, max-age=60, s-maxage=300");
        return new HtmlParser().ParseDocument(html);
    }
}
