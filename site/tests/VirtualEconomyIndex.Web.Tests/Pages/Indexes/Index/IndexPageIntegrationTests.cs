using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Indexes.Index;

/// <summary>The index page against the sample database (task WEB-040 step 4, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexPageIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task Every_index_of_the_sample_data_has_a_public_page_with_a_value_a_chart_constituents_and_a_citation()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var list = await scope.ServiceProvider.GetRequiredService<IIndexListQuery>().GetAsync(CancellationToken.None);
        Assert.NotEmpty(list.Indexes);

        foreach (var index in list.Indexes)
        {
            var path = $"/indexes/{index.Slug}/";
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            var html = await response.Content.ReadAsStringAsync();

            PublicPageAssertions.AssertPublicPage(response, html, path, "index, follow, max-image-preview:large", "public");
            var document = new HtmlParser().ParseDocument(html);
            Assert.Equal(index.Name, document.QuerySelector("h1")!.TextContent.Trim());
            Assert.Matches(@"^[\d,]+\.\d{2}$", document.QuerySelector("[data-index-value]")!.TextContent);
            Assert.NotEmpty(document.QuerySelectorAll("main .index-chart .price-chart__data tbody tr"));
            Assert.StartsWith("/cs2/items/", document.QuerySelector("#constituents tbody a")!.GetAttribute("href"), StringComparison.Ordinal);
            Assert.StartsWith($"Virtual Economy Index, {index.Name}, close of ", document.QuerySelector("[data-citation]")!.TextContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task An_unknown_index_is_a_404()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/indexes/no-such-index/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
