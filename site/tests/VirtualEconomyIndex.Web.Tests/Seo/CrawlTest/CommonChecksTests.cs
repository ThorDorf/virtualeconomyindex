using System.Net;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>One valid page passes every check; each broken line makes exactly its own check fail.</summary>
public sealed class CommonChecksTests
{
    public static TheoryData<string, string, string> BrokenPages => new()
    {
        { nameof(CommonChecks.Headings), "<h2>Price history</h2>", "<h1>Second</h1><h2>Price history</h2>" },
        { nameof(CommonChecks.Headings), "<h3>Fees</h3>", "<h4>Fees</h4>" },
        { nameof(CommonChecks.Headings), "<h1>AK-47 | Redline</h1>", string.Empty },
        { nameof(CommonChecks.Robots), "content=\"index, follow, max-image-preview:large\"", "content=\"noindex, follow\"" },
        { nameof(CommonChecks.Breadcrumb), "<li>Redline</li>", "<li>Vulcan</li>" },
        { nameof(CommonChecks.Breadcrumb), "<nav class=\"breadcrumb\"><ol><li><a href=\"/\">Home</a></li><li>Redline</li></ol></nav>", string.Empty },
        { nameof(CommonChecks.StructuredData), "\"@type\":\"WebPage\"", "\"@type\":\"FAQPage\"" },
        { nameof(CommonChecks.StructuredData), "\"@type\":\"WebPage\"", "\"@type\":\"WebPage\",\"potentialAction\":{}" },
        { nameof(CommonChecks.StructuredData), "</head>", "<script type=\"application/ld+json\">{}</script></head>" },
        { nameof(CommonChecks.OpenGraph), "property=\"og:locale\" content=\"en_US\"", "property=\"og:locale\" content=\"en\"" },
        { nameof(CommonChecks.OpenGraph), "property=\"og:image:alt\"", "property=\"og:image:text\"" },
        { nameof(CommonChecks.OpenGraph), "property=\"og:type\" content=\"website\"", "property=\"og:type\" content=\"article\"" },
        { nameof(CommonChecks.Freshness), "<time datetime=\"2026-12-31T12:00:00Z\">", "<time datetime=\"2026-12-31T12:00:01Z\">" },
        { nameof(CommonChecks.Freshness), "<time datetime=\"2026-12-31T12:00:00Z\">31 December 2026</time>", string.Empty },
        { nameof(CommonChecks.Freshness), "\"dateModified\":\"2026-12-31T12:00:00Z\"", "\"dateModified\":\"2026-12-30T12:00:00Z\"" },
        { nameof(CommonChecks.Freshness), ",\"dateModified\":\"2026-12-31T12:00:00Z\"", string.Empty },
        { nameof(CommonChecks.Images), " width=\"256\"", string.Empty },
        { nameof(CommonChecks.Images), " alt=\"AK-47 Redline\"", string.Empty },
    };

    [Fact]
    public void A_valid_page_passes_every_check()
    {
        Assert.Empty(CrawlPageFixture.FailingRules(CrawlPageFixture.Item()));
    }

    [Theory]
    [MemberData(nameof(BrokenPages))]
    public void A_broken_line_fails_exactly_its_own_check(string rule, string text, string brokenText)
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath);
        Assert.Contains(text, html, StringComparison.Ordinal);

        var page = CrawlPageFixture.Item(html.Replace(text, brokenText, StringComparison.Ordinal));

        Assert.Equal([rule], CrawlPageFixture.FailingRules(page));
    }

    [Theory]
    [InlineData("Too short a title")]
    [InlineData("A title that is longer than sixty characters is cut off in results")]
    public void A_title_outside_30_to_60_characters_fails(string title)
    {
        // The Open Graph title repeats the title, so both are replaced.
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath).Replace("AK-47 Redline Price, Chart and Markets", title, StringComparison.Ordinal);

        Assert.Equal([nameof(CommonChecks.Title)], CrawlPageFixture.FailingRules(CrawlPageFixture.Item(html)));
    }

    [Theory]
    [InlineData(" and every exterior", "")]
    [InlineData("every exterior.", "every exterior, with the lowest ask of each one.")]
    public void A_description_outside_120_to_155_characters_fails(string text, string replacement)
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath).Replace(text, replacement, StringComparison.Ordinal);

        Assert.Equal([nameof(CommonChecks.Description)], CrawlPageFixture.FailingRules(CrawlPageFixture.Item(html)));
    }

    [Theory]
    [InlineData("/cs2/items/ak-47-vulcan/")]
    [InlineData("/cs2/items/ak-47-redline/?range=30-days")]
    public void A_canonical_that_names_another_address_fails(string canonicalPath)
    {
        var html = CrawlPageFixture.Html(canonicalPath);

        Assert.Equal([nameof(CommonChecks.Canonical)], CrawlPageFixture.FailingRules(CrawlPageFixture.Item(html)));
    }

    [Fact]
    public void An_address_with_other_parameters_names_the_bare_address()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath);
        var page = CrawlPageFixture.Page(CrawlPageFixture.ItemPath + "?range=30-days", html);

        Assert.Empty(CommonChecks.Canonical(page));
    }

    [Theory]
    [InlineData("noindex, follow", true)]
    [InlineData("index, follow, max-image-preview:large", true)]
    [InlineData("noindex, nofollow", false)]
    public void The_answer_of_a_tool_may_be_kept_out_of_search_results(string robots, bool isAccepted)
    {
        const string toolPath = "/cs2/tools/what-if-you-had-bought/";
        var page = CrawlPageFixture.Page(toolPath + "?item=ak-47-redline", CrawlPageFixture.Html(toolPath, robots));

        Assert.Equal(isAccepted, CommonChecks.Robots(page).Count == 0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(IndexState.Hidden)]
    [InlineData(IndexState.NoIndex)]
    public void A_robots_meta_that_differs_from_the_stored_state_fails(IndexState? storedState)
    {
        var page = CrawlPageFixture.Item() with { StoredState = storedState };

        Assert.Equal([nameof(CommonChecks.Robots)], CrawlPageFixture.FailingRules(page));
    }

    [Fact]
    public void Structured_data_that_is_not_json_fails()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath).Replace("{\"@context\"", "{\"@context", StringComparison.Ordinal);

        Assert.Contains("the JSON-LD is not valid JSON", CommonChecks.StructuredData(CrawlPageFixture.Item(html)).Select(failure => failure.Detail));
    }

    [Fact]
    public void A_time_shown_as_a_date_is_compared_as_a_date()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath);

        Assert.Empty(CommonChecks.Freshness(CrawlPageFixture.Item(html.Replace("<time datetime=\"2026-12-31T12:00:00Z\">", "<time datetime=\"2026-12-31\">", StringComparison.Ordinal))));
        Assert.NotEmpty(CommonChecks.Freshness(CrawlPageFixture.Item(html.Replace("<time datetime=\"2026-12-31T12:00:00Z\">", "<time datetime=\"2026-12-30\">", StringComparison.Ordinal))));
    }

    [Theory]
    [InlineData("Cache-Control", "private, no-store", nameof(CommonChecks.Caching))]
    [InlineData("ETag", null, nameof(CommonChecks.Caching))]
    [InlineData("Last-Modified", null, nameof(CommonChecks.Freshness))]
    [InlineData("Set-Cookie", "theme=dark", nameof(CommonChecks.Cookies))]
    public void A_wrong_header_fails_exactly_its_own_check(string name, string? value, string rule)
    {
        var page = CrawlPageFixture.WithHeader(CrawlPageFixture.Item(), name, value);

        Assert.Equal([rule], CrawlPageFixture.FailingRules(page));
    }

    [Fact]
    public void A_repeat_request_that_is_not_answered_304_fails()
    {
        var page = CrawlPageFixture.Item() with { RepeatStatusCode = HttpStatusCode.OK };

        Assert.Equal([nameof(CommonChecks.Caching)], CrawlPageFixture.FailingRules(page));
    }
}
