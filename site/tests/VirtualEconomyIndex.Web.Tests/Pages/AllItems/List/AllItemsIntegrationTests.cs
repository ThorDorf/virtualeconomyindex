using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.AllItems.List;

/// <summary><c>/cs2/all-items/</c> against the sample database (WEB-045 step 5).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AllItemsIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string AllItemsPath = "/cs2/all-items/";
    private const string IndexableItemPath = "/cs2/items/ak-47-redline/";
    private const string NoIndexItemPath = "/cs2/items/sticker-crown-foil/";

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_page_lists_the_indexable_items_and_not_the_noindex_item()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(AllItemsPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, AllItemsPath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("All Counter-Strike 2 items", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.Contains(document.QuerySelectorAll("main a"), link => link.GetAttribute("href") == IndexableItemPath && link.TextContent.Trim() == "AK-47 | Redline");
        Assert.DoesNotContain(document.QuerySelectorAll("a"), link => link.GetAttribute("href") == NoIndexItemPath);

        // The star of a knife is not a letter: it stands under K, between A and M, and every letter has a link.
        var letters = document.QuerySelectorAll(".letter-group__letter").Select(letter => letter.TextContent.Trim()).ToList();
        Assert.Equal(letters.Order(StringComparer.Ordinal), letters);
        Assert.Contains("K", letters);
        Assert.Equal(letters, document.QuerySelectorAll(".letter-links a").Select(link => link.TextContent.Trim()));
    }

    [Fact]
    public async Task A_page_beyond_the_last_page_is_not_found()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(AllItemsPath + "?page=99", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
