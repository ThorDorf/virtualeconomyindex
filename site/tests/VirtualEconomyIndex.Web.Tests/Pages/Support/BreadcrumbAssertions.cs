using System.Net;
using AngleSharp.Dom;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

/// <summary>Checks the breadcrumb of an item or case page.</summary>
internal static class BreadcrumbAssertions
{
    /// <summary>The home page is linked, and every page the breadcrumb links to answers 200.</summary>
    public static async Task AssertLinksOnlyServedPagesAsync(HttpClient client, IParentNode document)
    {
        var links = document.QuerySelectorAll("nav.breadcrumb a").Select(link => link.GetAttribute("href")!).ToList();
        Assert.Contains("/", links);
        foreach (var link in links)
        {
            using var response = await client.GetAsync(new Uri(link, UriKind.Relative));
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"The breadcrumb links to {link}, which answers {(int)response.StatusCode}.");
        }
    }
}
