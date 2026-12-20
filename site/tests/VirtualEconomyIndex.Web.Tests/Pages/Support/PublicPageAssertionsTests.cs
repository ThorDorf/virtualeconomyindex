using System.Net;
using System.Text;
using Xunit.Sdk;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class PublicPageAssertionsTests
{
    private const string CanonicalPath = "/cs2/items/ak-47-redline/";
    private const string Robots = "index, follow";
    private const string CacheControl = "public, max-age=60, s-maxage=300, stale-while-revalidate=86400";
    private const string CacheControlPrefix = "public, max-age=60";

    [Fact]
    public void A_valid_public_page_passes()
    {
        using var response = CreateResponse();

        PublicPageAssertions.AssertPublicPage(response, BuildHtml(), CanonicalPath, Robots, CacheControlPrefix);
    }

    [Fact]
    public void A_paged_canonical_with_its_query_passes()
    {
        using var response = CreateResponse();

        PublicPageAssertions.AssertPublicPage(
            response, BuildHtml(canonical: "https://virtualeconomyindex.com/cs2/rifles/?page=2"), "/cs2/rifles/?page=2", Robots, CacheControlPrefix);
    }

    [Fact]
    public void A_status_other_than_200_fails()
    {
        using var response = CreateResponse(HttpStatusCode.NotFound);

        AssertFails(response, BuildHtml());
    }

    [Theory]
    [InlineData("")]
    [InlineData("<h1>Second heading</h1>")]
    public void Not_exactly_one_h1_fails(string extraBody)
    {
        using var response = CreateResponse();
        var html = extraBody.Length == 0 ? BuildHtml(heading: string.Empty) : BuildHtml(extraBody: extraBody);

        AssertFails(response, html);
    }

    [Theory]
    [InlineData("/cs2/items/ak-47-redline/")]
    [InlineData("https://virtualeconomyindex.com/cs2/items/ak-47-vulcan/")]
    [InlineData("https://virtualeconomyindex.com/cs2/items/ak-47-redline/?sort=price")]
    public void A_relative_or_different_canonical_fails(string canonical)
    {
        using var response = CreateResponse();

        AssertFails(response, BuildHtml(canonical: canonical));
    }

    [Fact]
    public void A_different_robots_content_fails()
    {
        using var response = CreateResponse();

        AssertFails(response, BuildHtml(robots: "noindex, follow"));
    }

    [Fact]
    public void A_cookie_fails()
    {
        using var response = CreateResponse();
        response.Headers.TryAddWithoutValidation("Set-Cookie", "session=1; path=/");

        AssertFails(response, BuildHtml());
    }

    [Fact]
    public void A_different_cache_control_fails()
    {
        using var response = CreateResponse(cacheControl: "private, no-store");

        AssertFails(response, BuildHtml());
    }

    [Fact]
    public void Two_json_ld_scripts_fail()
    {
        using var response = CreateResponse();
        const string script = "<script type=\"application/ld+json\">{}</script>";

        AssertFails(response, BuildHtml(head: script + script));
    }

    [Fact]
    public void A_post_form_fails()
    {
        using var response = CreateResponse();

        AssertFails(response, BuildHtml(extraBody: "<form method=\"POST\" action=\"/x/\"></form>"));
    }

    [Fact]
    public void A_get_form_passes()
    {
        using var response = CreateResponse();

        PublicPageAssertions.AssertPublicPage(
            response, BuildHtml(extraBody: "<form method=\"get\" action=\"/search/\"></form>"), CanonicalPath, Robots, CacheControlPrefix);
    }

    private static void AssertFails(HttpResponseMessage response, string html) =>
        Assert.ThrowsAny<XunitException>(() =>
            PublicPageAssertions.AssertPublicPage(response, html, CanonicalPath, Robots, CacheControlPrefix));

    private static HttpResponseMessage CreateResponse(HttpStatusCode status = HttpStatusCode.OK, string cacheControl = CacheControl)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(string.Empty, Encoding.UTF8, "text/html") };
        response.Headers.TryAddWithoutValidation("Cache-Control", cacheControl);
        return response;
    }

    private static string BuildHtml(
        string canonical = "https://virtualeconomyindex.com" + CanonicalPath,
        string robots = Robots,
        string heading = "<h1>AK-47 | Redline</h1>",
        string head = "<script type=\"application/ld+json\">{}</script>",
        string extraBody = "") =>
        $"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <title>AK-47 | Redline</title>
        <link rel="canonical" href="{canonical}">
        <meta name="robots" content="{robots}">
        {head}
        </head>
        <body><main>{heading}{extraBody}</main></body>
        </html>
        """;
}
