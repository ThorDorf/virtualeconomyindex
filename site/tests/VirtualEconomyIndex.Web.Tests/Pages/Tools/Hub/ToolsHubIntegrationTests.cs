using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.Hub;

/// <summary>
/// The hub in the Web host. The canonical link and the robots meta are not in the HTML yet (the head tag of the layout
/// is task DES-075); the canonical path and the index state are asserted on the page model in
/// <see cref="ToolsHubModelTests"/> until then.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ToolsHubIntegrationTests
{
    private const string HubPath = "/cs2/tools/";

    // Editorial policy: browser maximum age 60 seconds, shared maximum age 3600 seconds (configuration Web.SeoCaching.json).
    private const string EditorialCacheControlPrefix = "public, max-age=60, s-maxage=3600";

    [Fact]
    public async Task The_hub_answers_200_without_a_cookie_and_lists_the_game_tools_in_order()
    {
        using var factory = new ToolsHubWebApplicationFactory();
        using var client = CreateClient(factory);

        using var response = await client.GetAsync(HubPath);
        var html = await response.Content.ReadAsStringAsync();

        AssertPublicResponse(response, html, EditorialCacheControlPrefix);
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Counter-Strike 2 tools", document.QuerySelector("h1")?.TextContent.Trim());
        var links = document.QuerySelectorAll("main a.feature-card[href]")
            .Select(anchor => anchor.GetAttribute("href"))
            .ToList();
        Assert.Equal(["/cs2/tools/first-tool/", "/cs2/tools/second-tool/"], links);
    }

    [Fact]
    public async Task A_query_string_is_ignored_and_answers_the_same_page()
    {
        using var factory = new ToolsHubWebApplicationFactory();
        using var client = CreateClient(factory);

        using var response = await client.GetAsync(HubPath + "?utm_source=test");
        var html = await response.Content.ReadAsStringAsync();

        AssertPublicResponse(response, html, EditorialCacheControlPrefix);
    }

    [Fact]
    public async Task A_game_without_a_released_record_is_not_found()
    {
        using var factory = new ToolsHubWebApplicationFactory();
        using var client = CreateClient(factory);

        using var response = await client.GetAsync("/rust/tools/");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpClient CreateClient(ToolsHubWebApplicationFactory factory) =>
        factory.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    private static void AssertPublicResponse(HttpResponseMessage response, string html, string cacheControlPrefix)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.NonValidated.Contains("Set-Cookie"), "A public page must not set a cookie (decision HOST-2).");

        var cacheControl = response.Headers.NonValidated.TryGetValues("Cache-Control", out var values)
            ? string.Join(", ", values)
            : string.Empty;
        Assert.StartsWith(cacheControlPrefix, cacheControl, StringComparison.Ordinal);

        var document = new HtmlParser().ParseDocument(html);
        Assert.Single(document.QuerySelectorAll("h1"));
        var postForms = document.QuerySelectorAll("form")
            .Count(form => string.Equals(form.GetAttribute("method"), "post", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, postForms);
    }
}
