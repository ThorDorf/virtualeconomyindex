using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// Hand-written pages that pass every check. A test changes one thing with <c>Replace</c> and expects exactly one rule to
/// fail, which also proves that no other rule reacts to the change.
/// </summary>
internal static class CrawlPageFixture
{
    public const string ItemPath = "/cs2/items/ak-47-redline/";

    public const string VariantPath = "/cs2/items/ak-47-redline/field-tested/";

    public const string ListPath = "/cs2/rifles/";

    public const string ProductNode =
        """{"@type":"Product","name":"AK-47 | Redline","offers":{"@type":"AggregateOffer","priceCurrency":"USD","lowPrice":"10.00"}}""";

    private const string LastModified = "Thu, 31 Dec 2026 12:00:00 GMT";

    private static readonly Func<CrawledPage, IReadOnlyList<CrawlFailure>>[] AllChecks =
    [
        CommonChecks.Title, CommonChecks.Description, CommonChecks.Headings, CommonChecks.Canonical, CommonChecks.Robots,
        CommonChecks.Breadcrumb, CommonChecks.StructuredData, CommonChecks.OpenGraph, CommonChecks.Freshness,
        CommonChecks.Caching, CommonChecks.Cookies, CommonChecks.Images,
        PageTypeChecks.HeadingOrder, PageTypeChecks.ProductMarkup, PageTypeChecks.UnreleasedVariant,
        PageTypeChecks.ItemListMarkup, PageTypeChecks.Pagination, PageTypeChecks.LaterPage,
    ];

    /// <summary>The names of the rules that fail for the page, each once.</summary>
    public static IReadOnlyList<string> FailingRules(CrawledPage page) =>
        AllChecks.SelectMany(check => check(page)).Select(failure => failure.Rule).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>The HTML of a valid page at <paramref name="path"/> with the given extra JSON-LD nodes.</summary>
    public static string Html(string path, string robots = "index, follow, max-image-preview:large", string titleSuffix = "", params string[] nodes)
    {
        var graph = string.Join(
            ',',
            nodes.Prepend("""{"@type":"WebPage","dateModified":"2026-12-31T12:00:00Z"}""")
                .Prepend("""{"@type":"BreadcrumbList","itemListElement":[{"@type":"ListItem","position":1,"name":"Home"},{"@type":"ListItem","position":2,"name":"Redline"}]}"""));
        var title = "AK-47 Redline Price, Chart and Markets" + titleSuffix;
        const string description =
            "AK-47 Redline costs from $10.00 across 4 marketplaces. See 90 days of price history, the spread between markets and every exterior.";
        var canonical = CommonChecks.PublicOrigin + path;
        return $"""
            <!DOCTYPE html>
            <html><head>
            <title>{title}</title>
            <meta name="description" content="{description}">
            <link rel="canonical" href="{canonical}">
            <meta name="robots" content="{robots}">
            <meta property="og:site_name" content="Virtual Economy Index">
            <meta property="og:type" content="website">
            <meta property="og:title" content="{title}">
            <meta property="og:description" content="{description}">
            <meta property="og:url" content="{canonical}">
            <meta property="og:image" content="https://virtualeconomyindex.com/images/social-default.png">
            <meta property="og:image:width" content="1200">
            <meta property="og:image:height" content="630">
            <meta property="og:image:alt" content="Virtual Economy Index">
            <meta property="og:locale" content="en_US">
            <meta name="twitter:card" content="summary_large_image">
            <script type="application/ld+json">[GRAPH]</script>
            </head><body><main>
            <nav class="breadcrumb"><ol><li><a href="/">Home</a></li><li>Redline</li></ol></nav>
            <h1>AK-47 | Redline</h1>
            <img src="/image.webp" width="256" height="192" alt="AK-47 Redline">
            <p>Daily data updated <time datetime="2026-12-31T12:00:00Z">31 December 2026</time></p>
            <h2>Price by marketplace</h2><h3>Fees</h3>
            <h2>Price history</h2>
            </main></body></html>
            """.Replace("[GRAPH]", $$"""{"@context":"https://schema.org","@graph":[{{graph}}]}""", StringComparison.Ordinal);
    }

    /// <summary>A released item page.</summary>
    public static CrawledPage Item(string? html = null) => Page(ItemPath, html ?? Html(ItemPath));

    /// <summary>A variant page that is not released.</summary>
    public static CrawledPage UnreleasedVariant(string? html = null) =>
        Page(VariantPath, html ?? Html(VariantPath, "noindex, follow")) with { StoredState = IndexState.NoIndex };

    /// <summary>A released variant page with the given Product node.</summary>
    public static CrawledPage VariantWithProduct(string productNode) => Page(VariantPath, Html(VariantPath, nodes: productNode));

    /// <summary>The first page of a list with three pages.</summary>
    public static CrawledPage List(int entryCount = 50) =>
        Page(ListPath, Html(ListPath, nodes: ItemListNode(entryCount))) with
        {
            Pagination = new PaginationProbe(HttpStatusCode.MovedPermanently, ListPath, 4, HttpStatusCode.NotFound),
        };

    /// <summary>The second page of the same list.</summary>
    public static CrawledPage SecondListPage(string titleSuffix = " - Page 2", string? canonicalPath = null) =>
        Page(ListPath + "?page=2", Html(canonicalPath ?? ListPath + "?page=2", titleSuffix: titleSuffix, nodes: ItemListNode(50)));

    public static CrawledPage Page(string path, string? html, HttpStatusCode statusCode = HttpStatusCode.OK, params string[] linkedFromPaths) =>
        new(path, statusCode, Headers(), html is null ? null : new HtmlParser().ParseDocument(html), linkedFromPaths)
        {
            StoredState = IndexState.Indexable,
            RepeatStatusCode = HttpStatusCode.NotModified,
        };

    public static CrawledPage WithHeader(CrawledPage page, string name, string? value)
    {
        var headers = new Dictionary<string, string>(page.Headers, StringComparer.OrdinalIgnoreCase);
        headers.Remove(name);
        if (value is not null)
        {
            headers[name] = value;
        }

        return page with { Headers = headers };
    }

    private static Dictionary<string, string> Headers() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cache-Control"] = "public, max-age=60, s-maxage=300",
        ["ETag"] = "\"0123\"",
        ["Last-Modified"] = LastModified,
    };

    private static string ItemListNode(int entryCount)
    {
        var entries = string.Join(',', Enumerable.Range(1, entryCount).Select(position => $$"""{"@type":"ListItem","position":{{position}}}"""));
        return $$"""{"@type":"ItemList","itemListElement":[{{entries}}]}""";
    }
}
