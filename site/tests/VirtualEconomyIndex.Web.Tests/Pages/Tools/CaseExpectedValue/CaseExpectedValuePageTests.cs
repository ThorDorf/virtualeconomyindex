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
    public async Task The_page_opens_with_a_case_and_shows_what_can_come_out()
    {
        var document = await GetAsync(PagePath);

        Assert.StartsWith("Average result of one opening", document.AnswerText(), StringComparison.Ordinal);
        Assert.Equal("$3.39", document.Facts()[0]);
        Assert.Equal(("0.90", "2.49"), (document.FieldValue("case-price"), document.FieldValue("key-price")));
        Assert.NotEmpty(document.QuerySelectorAll("#tool-results a[href='/cs2/items/ak-47-inheritance/']"));
        Assert.Equal("?case=kilowatt-case", document.QuerySelector("#pick-kilowatt-case")!.GetAttribute("href"));
    }

    [Fact]
    public async Task Own_prices_and_openings_change_the_result_and_stay_in_the_links()
    {
        var document = await GetAsync(PagePath + "?case=kilowatt-case&key-price=0&quantity=10");

        Assert.StartsWith("Average result of 10 openings", document.AnswerText(), StringComparison.Ordinal);
        Assert.Equal("$9.00", document.Facts()[0]);
        Assert.Contains("?case=kilowatt-case&key-price=0&quantity=100", document.QuerySelectorAll("#tool-openings a").Select(link => link.GetAttribute("href")));
    }

    [Theory]
    [InlineData("case=no-such-case", null)]
    [InlineData("case-price=abc", "case-price")]
    [InlineData("key-price=-1", "key-price")]
    [InlineData("quantity=0", null)]
    public async Task A_wrong_input_is_explained_and_shows_no_answer(string query, string? fieldName)
    {
        var document = await GetAsync(PagePath + "?" + query);

        Assert.Equal(fieldName is null ? [] : [fieldName], document.InvalidFields());
        Assert.Null(document.Answer());
        Assert.NotEmpty(document.QuerySelectorAll(".tool__errors li"));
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
