using System.Net;
using System.Text.Json.Nodes;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The lines of playbook section 11.2 that hold for some page types only. Rules are named after the methods.</summary>
public static class PageTypeChecks
{
    private const int MaximumItemListEntries = 50;

    /// <summary>List, movers and HTML sitemap pages: the group of section 11.2 that is split into numbered pages.</summary>
    public static bool IsPagedList(CrawlPageType pageType) =>
        pageType is CrawlPageType.ItemList or CrawlPageType.Movers or CrawlPageType.AllItems;

    /// <summary>The expected H2 texts that are present appear in the order of <see cref="ExpectedHeadings"/>.</summary>
    public static IReadOnlyList<CrawlFailure> HeadingOrder(CrawledPage page) => CommonChecks.Check(page, nameof(HeadingOrder), (document, fail) =>
    {
        if (!ExpectedHeadings.ByPageType.TryGetValue(page.PageType, out var expected))
        {
            return;
        }

        var found = document.QuerySelectorAll("h2")
            .Select(heading => heading.TextContent.Trim())
            .Where(text => expected.Contains(text, StringComparer.Ordinal))
            .ToList();
        var ordered = expected.Where(text => found.Contains(text, StringComparer.Ordinal)).ToList();
        if (!found.SequenceEqual(ordered, StringComparer.Ordinal))
        {
            fail($"found '{string.Join("; ", found)}', expected '{string.Join("; ", ordered)}'");
        }
    });

    /// <summary>
    /// <c>Product</c> only on variant and case pages, at most one, with an <c>AggregateOffer</c> in United States dollars
    /// and no rating (decision SEO-4).
    /// </summary>
    public static IReadOnlyList<CrawlFailure> ProductMarkup(CrawledPage page) => CommonChecks.Check(page, nameof(ProductMarkup), (document, fail) =>
    {
        var products = JsonLdReader.AllObjects(document).Where(node => JsonLdReader.HasType(node, "Product")).ToList();
        if (products.Count == 0)
        {
            return;
        }

        if (page.PageType is not (CrawlPageType.Variant or CrawlPageType.Case))
        {
            fail($"a Product node on a page of type {page.PageType}");
            return;
        }

        if (products.Count > 1)
        {
            fail($"{products.Count} Product nodes");
        }

        foreach (var product in products)
        {
            if (product["offers"] is not JsonObject offer || !JsonLdReader.HasType(offer, "AggregateOffer"))
            {
                fail("the Product has no AggregateOffer");
            }
            else if (JsonLdReader.Text(offer["priceCurrency"]) != "USD")
            {
                fail($"priceCurrency '{JsonLdReader.Text(offer["priceCurrency"])}'");
            }

            if (product.ContainsKey("aggregateRating") || product.ContainsKey("review"))
            {
                fail("the Product has a rating or review");
            }
        }
    });

    /// <summary>A variant page that is not released: <c>noindex, follow</c>, self-canonical, in no sitemap (decision URL-2).</summary>
    public static IReadOnlyList<CrawlFailure> UnreleasedVariant(CrawledPage page) => CommonChecks.Check(page, nameof(UnreleasedVariant), (document, fail) =>
    {
        if (page.PageType != CrawlPageType.Variant || page.StoredState != IndexState.NoIndex)
        {
            return;
        }

        var robots = document.QuerySelector("meta[name='robots']")?.GetAttribute("content");
        if (robots != "noindex, follow")
        {
            fail($"robots '{robots}'");
        }

        var canonical = document.QuerySelector("link[rel='canonical']")?.GetAttribute("href");
        if (canonical != CommonChecks.PublicOrigin + page.ExpectedCanonicalPath)
        {
            fail($"canonical '{canonical}'");
        }

        if (page.SitemapFiles.Count > 0)
        {
            fail($"listed in {string.Join(", ", page.SitemapFiles)}");
        }
    });

    /// <summary>Collection, list, movers and HTML sitemap pages have one <c>ItemList</c> of at most 50 entries (section 5.1).</summary>
    public static IReadOnlyList<CrawlFailure> ItemListMarkup(CrawledPage page) => CommonChecks.Check(page, nameof(ItemListMarkup), (document, fail) =>
    {
        if (page.PageType != CrawlPageType.Collection && !IsPagedList(page.PageType))
        {
            return;
        }

        var lists = JsonLdReader.AllObjects(document).Where(node => JsonLdReader.HasType(node, "ItemList")).ToList();
        if (lists.Count != 1)
        {
            fail($"{lists.Count} ItemList nodes");
            return;
        }

        var entryCount = (lists[0]["itemListElement"] as JsonArray)?.Count ?? 0;
        if (entryCount is 0 or > MaximumItemListEntries)
        {
            fail($"{entryCount} ItemList entries, allowed 1 to {MaximumItemListEntries}");
        }
    });

    /// <summary>A paged list answers 301 to its bare address for <c>?page=1</c> and 404 beyond its last page (section 4.2).</summary>
    public static IReadOnlyList<CrawlFailure> Pagination(CrawledPage page) => CommonChecks.Check(page, nameof(Pagination), (_, fail) =>
    {
        if (page.Pagination is not { } probe)
        {
            return;
        }

        if (probe.FirstPageStatusCode != HttpStatusCode.MovedPermanently || probe.FirstPageLocation != page.BarePath)
        {
            fail($"?page=1 answered {(int)probe.FirstPageStatusCode} to '{probe.FirstPageLocation}'");
        }

        if (probe.BeyondLastPageStatusCode != HttpStatusCode.NotFound)
        {
            fail($"?page={probe.BeyondLastPageNumber} is beyond the last page and answered {(int)probe.BeyondLastPageStatusCode}");
        }
    });

    /// <summary>Page 2 and later of a list: self-canonical, with <c> - Page {n}</c> in the title (section 4.4).</summary>
    public static IReadOnlyList<CrawlFailure> LaterPage(CrawledPage page) => CommonChecks.Check(page, nameof(LaterPage), (document, fail) =>
    {
        if (page.PageNumber < 2)
        {
            return;
        }

        var canonical = document.QuerySelector("link[rel='canonical']")?.GetAttribute("href");
        if (canonical != CommonChecks.PublicOrigin + page.Path)
        {
            fail($"canonical '{canonical}'");
        }

        var title = document.QuerySelector("head > title")?.TextContent ?? string.Empty;
        if (!title.Contains($" - Page {page.PageNumber}", StringComparison.Ordinal))
        {
            fail($"title '{title}'");
        }
    });
}
