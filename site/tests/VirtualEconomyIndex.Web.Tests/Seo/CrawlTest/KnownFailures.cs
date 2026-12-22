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
        new("/cs2/cases/$", nameof(SiteGraphChecks.InternalLinks), "WEB-026 adds the case list page"),
        new("/cs2/tools/case-expected-value/", nameof(SiteGraphChecks.InternalLinks), "TLS-014 adds the case expected value page"),
        new("/learn/", nameof(SiteGraphChecks.InternalLinks), "WEB-041 adds the article pages"),
        new("/cs2/cases/", nameof(SiteGraphChecks.Reachability), "WEB-026 adds the case list page"),
        new("/glossary/", nameof(SiteGraphChecks.Reachability), "a home page or footer change must link the glossary hub"),

        // Hand-written pages that exist on the live site and are missing from the sample data set.
        new("/about/$", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/contact/$", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/legal/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/methodology/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),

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
