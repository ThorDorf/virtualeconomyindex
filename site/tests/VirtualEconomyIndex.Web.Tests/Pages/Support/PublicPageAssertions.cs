using System.Net;
using AngleSharp.Html.Parser;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

/// <summary>
/// The response checks every public page's integration test makes (convention W12 of <c>docs/tasks/WEB-pages.md</c>;
/// architecture sections 3.1, 3.3 and 3.5; playbook sections 3.1 and 3.6).
/// </summary>
public static class PublicPageAssertions
{
    /// <summary>
    /// Asserts status 200, exactly one <c>h1</c>, one canonical link that is absolute and whose path and query equal
    /// <paramref name="canonicalPath"/>, one robots meta with the content <paramref name="robotsContent"/>, no
    /// <c>Set-Cookie</c> header, a <c>Cache-Control</c> header that starts with <paramref name="cacheControlPrefix"/>, at
    /// most one JSON-LD script and no POST form.
    /// </summary>
    public static void AssertPublicPage(HttpResponseMessage response, string html, string canonicalPath, string robotsContent, string cacheControlPrefix)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(canonicalPath);
        ArgumentNullException.ThrowIfNull(robotsContent);
        ArgumentNullException.ThrowIfNull(cacheControlPrefix);

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected status 200, got {(int)response.StatusCode}.");

        var document = new HtmlParser().ParseDocument(html);

        var headingCount = document.QuerySelectorAll("h1").Length;
        Assert.True(headingCount == 1, $"Expected exactly one h1, found {headingCount}.");

        var canonicalLinks = document.QuerySelectorAll("link[rel='canonical']");
        Assert.True(canonicalLinks.Length == 1, $"Expected exactly one canonical link, found {canonicalLinks.Length}.");
        var canonicalHref = canonicalLinks[0].GetAttribute("href") ?? string.Empty;
        Assert.True(
            Uri.TryCreate(canonicalHref, UriKind.Absolute, out var canonical)
                && (canonical.Scheme == Uri.UriSchemeHttps || canonical.Scheme == Uri.UriSchemeHttp),
            $"The canonical '{canonicalHref}' is not an absolute HTTP or HTTPS URL.");
        Assert.True(
            string.Equals(canonical!.PathAndQuery, canonicalPath, StringComparison.Ordinal),
            $"Expected the canonical path '{canonicalPath}', found '{canonical.PathAndQuery}' in '{canonicalHref}'.");

        var robotsMetas = document.QuerySelectorAll("meta[name='robots']");
        Assert.True(robotsMetas.Length == 1, $"Expected exactly one robots meta, found {robotsMetas.Length}.");
        Assert.Equal(robotsContent, robotsMetas[0].GetAttribute("content"));

        Assert.False(
            response.Headers.NonValidated.Contains("Set-Cookie"),
            "A public page must not set a cookie (decision HOST-2).");

        var cacheControl = response.Headers.NonValidated.TryGetValues("Cache-Control", out var cacheControlValues)
            ? string.Join(", ", cacheControlValues)
            : string.Empty;
        Assert.True(
            cacheControl.StartsWith(cacheControlPrefix, StringComparison.Ordinal),
            $"Expected Cache-Control to start with '{cacheControlPrefix}', found '{cacheControl}'.");

        var structuredDataCount = document.QuerySelectorAll("script[type='application/ld+json']").Length;
        Assert.True(structuredDataCount <= 1, $"Expected at most one JSON-LD script, found {structuredDataCount}.");

        var postForms = document.QuerySelectorAll("form")
            .Count(form => string.Equals(form.GetAttribute("method"), "post", StringComparison.OrdinalIgnoreCase));
        Assert.True(postForms == 0, $"A public page must not contain a POST form; found {postForms}.");
    }
}
