namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// The only list of paths in this test. An entry excuses its failures; an entry that excuses nothing fails its fact, so
/// the list only shrinks. The task that fixes a page removes the page's entry.
/// </summary>
public static class KnownFailures
{
    public static readonly IReadOnlyList<KnownFailure> Entries =
    [
        // Hand-written pages that exist on the live site and are missing from the sample data set.
        new("/methodology/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/legal/cookies/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/contact/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/legal/terms/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),

        // The sample prices do not fill a round of the game: the page then says so and stays out of search engines.
        new("/cs2/updates/", nameof(CommonChecks.Robots), "the sample update has no text in content/updates, so the list is empty and rightly noindex; UpdatePagesIntegrationTests cover the full page"),
        new("/play/higher-or-lower/", nameof(CommonChecks.Robots), "give the sample data enough items with a picture and a daily close (follow-up for workstream DAT); HigherOrLowerPageTests cover the full page"),
        new("/play/higher-or-lower/", nameof(CommonChecks.Freshness), "the same: without a round there is no price date"),

        // Pages that differ from the playbook.
        new("/$", nameof(CommonChecks.Freshness), "the home page shows no update time and sends no Last-Modified (WEB-008 follow-up)"),
        new("/learn/$", nameof(CommonChecks.Freshness), "the sample articles have no text, so the hub is empty and has no update time (follow-up for workstream DAT)"),
        new("/cs2/tools/", nameof(CommonChecks.Freshness), "a tool opens with its answer and shows no update time (follow-up for workstream TLS)"),
        new("/api/docs/", nameof(CommonChecks.Freshness), "the description of the free data shows no update time (follow-up for its thread)"),
        new("/glossary/", nameof(CommonChecks.Freshness), "the glossary hub and term pages show no update time (WEB-042 follow-up)"),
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
