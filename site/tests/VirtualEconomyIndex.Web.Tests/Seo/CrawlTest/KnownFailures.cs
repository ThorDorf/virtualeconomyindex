namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// The only list of paths in this test. An entry excuses its failures; an entry that excuses nothing fails its fact, so
/// the list only shrinks. The task that fixes a page removes the page's entry.
/// </summary>
public static class KnownFailures
{
    public static readonly IReadOnlyList<KnownFailure> Entries =
    [
        // Pages that other pages or the sitemap already name, but that no task has built yet.
        new("/cs2/$", nameof(SiteGraphChecks.InternalLinks), "WEB-017 adds the game hub"),
        new("/cs2/cases/$", nameof(SiteGraphChecks.InternalLinks), "WEB-026 adds the case list page"),
        new("/cs2/rifles/", nameof(SiteGraphChecks.InternalLinks), "WEB-019 adds the item list pages"),
        new("/cs2/knives/$", nameof(SiteGraphChecks.InternalLinks), "WEB-019 adds the item list pages; the sample data also has no index state for this path"),
        new("/cs2/tools/case-expected-value/", nameof(SiteGraphChecks.InternalLinks), "TLS-014 adds the case expected value page"),
        new("/learn/", nameof(SiteGraphChecks.InternalLinks), "WEB-041 adds the article pages"),
        new("/cs2/rifles/", nameof(SiteGraphChecks.SitemapEntries), "WEB-019 adds the item list pages"),
        new("/cs2/collections/", nameof(SiteGraphChecks.SitemapEntries), "WEB-031 adds the collection page"),
        new("/indexes/", nameof(SiteGraphChecks.SitemapEntries), "WEB-040 adds the index page"),
        new("/marketplaces/", nameof(SiteGraphChecks.SitemapEntries), "WEB-036 adds the marketplace profile page"),
        new("/cs2/items/", nameof(SiteGraphChecks.Reachability), "WEB-017 adds the game hub, the way from the home page to the lists and items"),
        new("/cs2/cases/", nameof(SiteGraphChecks.Reachability), "WEB-017 adds the game hub and WEB-026 the case list page"),
        new("/glossary/", nameof(SiteGraphChecks.Reachability), "WEB-017 or a home page or footer change must link the glossary hub"),

        // Hand-written pages that exist on the live site and are missing from the sample data set.
        new("/about/$", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/contact/$", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/legal/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/methodology/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),

        // Item pages link every variant, also those whose page is Hidden (playbook section 2.1).
        new("/cs2/items/ak-47-inheritance/", nameof(SiteGraphChecks.InternalLinks), "the variant table and selector must not link a variant without a served page (WEB-020 and WEB-024 follow-up)"),
        new("/cs2/items/ak-47-redline/", nameof(SiteGraphChecks.InternalLinks), "the variant table and selector must not link a variant without a served page (WEB-020 and WEB-024 follow-up)"),
        new("/cs2/items/ak-47-vulcan/", nameof(SiteGraphChecks.InternalLinks), "the variant table and selector must not link a variant without a served page (WEB-020 and WEB-024 follow-up)"),
        new("/cs2/items/awp-asiimov/", nameof(SiteGraphChecks.InternalLinks), "the variant table and selector must not link a variant without a served page (WEB-020 and WEB-024 follow-up)"),
        new("/cs2/items/awp-dragon-lore/", nameof(SiteGraphChecks.InternalLinks), "the variant table and selector must not link a variant without a served page (WEB-020 and WEB-024 follow-up)"),
        new("/cs2/items/m4a1-s-cyrex/", nameof(SiteGraphChecks.InternalLinks), "the variant table and selector must not link a variant without a served page (WEB-020 and WEB-024 follow-up)"),

        // Pages that differ from the playbook.
        new("/$", nameof(CommonChecks.Freshness), "the home page shows no update time and sends no Last-Modified (WEB-008 follow-up)"),
        new("/glossary/", nameof(CommonChecks.Freshness), "the glossary hub and term pages show no update time (WEB-042 follow-up)"),
        new("/cs2/items/", nameof(PageTypeChecks.HeadingOrder), "product specification section 3.4 puts Variants before Price by marketplace, playbook section 3.3 after it; the owner of the documents decides"),
    ];

    /// <summary>The failures of <paramref name="rule"/> that no entry excuses, and one line per entry that excuses nothing.</summary>
    public static IReadOnlyList<string> Unexplained(string rule, IReadOnlyList<CrawlFailure> failures, IReadOnlyList<KnownFailure> entries)
    {
        ArgumentNullException.ThrowIfNull(failures);
        ArgumentNullException.ThrowIfNull(entries);

        var entriesOfRule = entries.Where(entry => entry.Rule == rule).ToList();
        return failures
            .Where(failure => !entriesOfRule.Any(entry => entry.Matches(failure)))
            .Select(failure => failure.ToString())
            .Concat(entriesOfRule
                .Where(entry => !failures.Any(entry.Matches))
                .Select(entry => $"{entry.PathPrefix}: {rule}: the known failure no longer occurs; remove its entry from KnownFailures"))
            .ToList();
    }
}
