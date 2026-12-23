using VirtualEconomyIndex.Testing;
using Xunit.Abstractions;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// Holds every page of the sample site against the machine-checkable lines of the definition of done (playbook section
/// 11.2). One crawl is shared by all facts. A page type is covered from the day its first page can be reached.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DefinitionOfDoneCrawlTests(SiteCrawler crawler, ITestOutputHelper output) : IClassFixture<SiteCrawler>
{
    private const int MaximumLinesShown = 20;

    [Fact]
    public void Titles_have_30_to_60_characters() => AssertPages(nameof(CommonChecks.Title), CommonChecks.Title);

    [Fact]
    public void Descriptions_have_120_to_155_characters() => AssertPages(nameof(CommonChecks.Description), CommonChecks.Description);

    [Fact]
    public void Pages_have_one_h1_and_no_skipped_heading_level() => AssertPages(nameof(CommonChecks.Headings), CommonChecks.Headings);

    [Fact]
    public void Canonicals_are_absolute_and_name_the_page_itself() => AssertPages(nameof(CommonChecks.Canonical), CommonChecks.Canonical);

    [Fact]
    public void Robots_metas_match_the_stored_index_state() => AssertPages(nameof(CommonChecks.Robots), CommonChecks.Robots);

    [Fact]
    public void Visible_breadcrumbs_equal_the_breadcrumb_list() => AssertPages(nameof(CommonChecks.Breadcrumb), CommonChecks.Breadcrumb);

    [Fact]
    public void Structured_data_is_one_valid_script_without_retired_types() => AssertPages(nameof(CommonChecks.StructuredData), CommonChecks.StructuredData);

    [Fact]
    public void Open_graph_fields_are_complete() => AssertPages(nameof(CommonChecks.OpenGraph), CommonChecks.OpenGraph);

    [Fact]
    public void Visible_time_equals_last_modified_and_date_modified() => AssertPages(nameof(CommonChecks.Freshness), CommonChecks.Freshness);

    [Fact]
    public void Pages_are_publicly_cacheable_and_answer_304() => AssertPages(nameof(CommonChecks.Caching), CommonChecks.Caching);

    [Fact]
    public void Pages_set_no_cookie() => AssertPages(nameof(CommonChecks.Cookies), CommonChecks.Cookies);

    [Fact]
    public void Images_have_width_height_and_alternative_text() => AssertPages(nameof(CommonChecks.Images), CommonChecks.Images);

    [Fact]
    public void Pages_have_no_inline_styles() => AssertPages(nameof(CommonChecks.InlineStyles), CommonChecks.InlineStyles);

    [Fact]
    public void Links_with_parameters_are_not_followed() => AssertPages(nameof(CommonChecks.ParameterLinks), CommonChecks.ParameterLinks);

    [Fact]
    public void Section_headings_are_in_the_specified_order() => AssertPages(nameof(PageTypeChecks.HeadingOrder), PageTypeChecks.HeadingOrder);

    [Fact]
    public void Product_markup_is_only_on_variant_and_case_pages() => AssertPages(nameof(PageTypeChecks.ProductMarkup), PageTypeChecks.ProductMarkup);

    [Fact]
    public void Unreleased_variants_are_noindex_self_canonical_and_in_no_sitemap() => AssertPages(nameof(PageTypeChecks.UnreleasedVariant), PageTypeChecks.UnreleasedVariant);

    [Fact]
    public void List_pages_have_an_item_list_of_at_most_50_entries() => AssertPages(nameof(PageTypeChecks.ItemListMarkup), PageTypeChecks.ItemListMarkup);

    [Fact]
    public void Lists_redirect_page_1_and_answer_404_beyond_the_last_page() => AssertPages(nameof(PageTypeChecks.Pagination), PageTypeChecks.Pagination);

    [Fact]
    public void Later_list_pages_are_self_canonical_with_the_page_in_the_title() => AssertPages(nameof(PageTypeChecks.LaterPage), PageTypeChecks.LaterPage);

    [Fact]
    public void Sitemap_entries_are_served_indexable_self_canonical_and_listed_once() =>
        AssertExplained(nameof(SiteGraphChecks.SitemapEntries), SiteGraphChecks.SitemapEntries(crawler.Crawl));

    [Fact]
    public void Internal_links_lead_to_served_pages() =>
        AssertExplained(nameof(SiteGraphChecks.InternalLinks), SiteGraphChecks.InternalLinks(crawler.Crawl));

    [Fact]
    public void Indexable_pages_are_reachable_from_the_home_page() =>
        AssertExplained(nameof(SiteGraphChecks.Reachability), SiteGraphChecks.Reachability(crawler.Crawl));

    [Fact]
    public void ReportsPageTypesFound()
    {
        var crawl = crawler.Crawl;
        output.WriteLine($"{crawl.Pages.Count} addresses in {crawl.Duration.TotalSeconds:0.0} seconds");
        var counts = crawl.HtmlPages.CountBy(page => page.PageType).ToDictionary();
        foreach (var pageType in Enum.GetValues<CrawlPageType>())
        {
            output.WriteLine($"{pageType}: {counts.GetValueOrDefault(pageType)}");
        }

        Assert.NotEmpty(crawl.HtmlPages);
        Assert.False(crawl.ReachedPageLimit, $"The crawl stopped at {SiteCrawler.MaximumPageCount} addresses, so some pages were not checked.");
    }

    private void AssertPages(string rule, Func<CrawledPage, IReadOnlyList<CrawlFailure>> check) =>
        AssertExplained(rule, crawler.Crawl.Pages.SelectMany(check).ToList());

    private void AssertExplained(string rule, IReadOnlyList<CrawlFailure> failures)
    {
        foreach (var failure in failures)
        {
            output.WriteLine(failure.ToString());
        }

        var lines = KnownFailures.Unexplained(rule, failures, KnownFailures.Entries);
        Assert.True(
            lines.Count == 0,
            $"{lines.Count} failures:{Environment.NewLine}{string.Join(Environment.NewLine, lines.Take(MaximumLinesShown))}");
    }
}
