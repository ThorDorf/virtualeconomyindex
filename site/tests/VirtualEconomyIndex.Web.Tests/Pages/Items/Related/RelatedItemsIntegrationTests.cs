using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using CatalogueItem = VirtualEconomyIndex.Domain.Catalogue.Item;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Related;

/// <summary>The related items and "Surprise me" on the item page against the sample database (task WEB-023).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RelatedItemsIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    /// <summary>The sample items have no pictures, so every item gets one.</summary>
    public async Task InitializeAsync()
    {
        await using var context = fixture.CreateContext();
        await context.Set<CatalogueItem>().ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ImageSourceUrl, "picture"));
    }

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task Every_related_item_answers_200_and_surprise_me_leads_to_an_item_page_without_being_cached_or_indexed()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative)));
        var links = document.QuerySelectorAll("section[aria-labelledby=related-items-heading] a.item-card__link");
        Assert.True(links.Length >= 2, "The item page shows no related items.");
        foreach (var link in links)
        {
            using var response = await client.GetAsync(new Uri(link.GetAttribute("href")!, UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var sentences = document.QuerySelector("section[aria-labelledby=data-summary-heading] p.data-summary")!.TextContent;
        Assert.Contains("AK-47 | Redline (Field-Tested)", sentences, StringComparison.Ordinal);
        Assert.Contains("days", sentences, StringComparison.Ordinal);

        var surprise = document.QuerySelector(".surprise-me a")!;
        Assert.Equal("nofollow", surprise.GetAttribute("rel"));
        using var redirect = await client.GetAsync(new Uri(surprise.GetAttribute("href")!, UriKind.Relative));
        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.Equal("no-store", redirect.Headers.CacheControl?.ToString());
        Assert.Equal("noindex, nofollow", string.Join(", ", redirect.Headers.GetValues("X-Robots-Tag")));

        using var target = await client.GetAsync(redirect.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, target.StatusCode);
    }
}
