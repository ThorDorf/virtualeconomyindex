using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.Press;

/// <summary><c>/press/</c> with the published text, against the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PressIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string SentenceToPaste = "Virtual Economy Index, a data site that sells no items and takes no money from gambling sites";

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_press_page_has_figures_logos_and_the_rules_to_cite_and_no_advertising()
    {
        using var host = await PublishedContentHost.CreateAsync(fixture, ("Page", "press/index.md", "/press/"));
        using var client = host.CreateClient();

        var html = await client.GetStringAsync(new Uri("/press/", UriKind.Relative));
        var page = new HtmlParser().ParseDocument(html);

        Assert.Equal("Press and media kit", Assert.Single(page.QuerySelectorAll("h1")).TextContent.Trim());
        Assert.Contains("VEI CS2 100, close of ", page.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(2, page.QuerySelector("main")!.TextContent.Split(SentenceToPaste).Length);
        Assert.Contains("Creative Commons Attribution 4.0", html, StringComparison.Ordinal);
        Assert.NotNull(page.QuerySelector("#embed-snippet"));
        Assert.DoesNotContain("advertising-slot", html, StringComparison.Ordinal);
        Assert.Contains(page.QuerySelectorAll("footer a"), link => link.GetAttribute("href") == "/press/");

        var downloads = page.QuerySelectorAll("a[download]").Select(link => link.GetAttribute("href")!).ToList();
        Assert.Equal(6, downloads.Count);
        foreach (var path in downloads)
        {
            using var file = await client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        }

        Assert.Contains("/press/", await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_press_page_or_note_that_is_not_published_is_not_found_and_not_linked()
    {
        using var host = await PublishedContentHost.CreateAsync(fixture);
        using var client = host.CreateClient();

        foreach (var path in new[] { "/press/", "/press/2026-12-22-nothing/" })
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        Assert.DoesNotContain("href=\"/press/\"", await client.GetStringAsync(new Uri("/", UriKind.Relative)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_press_note_is_served_below_the_press_page()
    {
        // Any published page text serves as the note.
        using var host = await PublishedContentHost.CreateAsync(fixture, ("Page", "pages/about.md", "/press/2026-12-22-a-note/"));
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri("/press/2026-12-22-a-note/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
