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
        new("/legal/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),
        new("/methodology/", nameof(SiteGraphChecks.InternalLinks), "add this page to the sample data (follow-up for workstream DAT); content/ has its published file"),

        // The sample data invents two articles; the real ones come from content/articles.
        new("/learn/how-cs2-skin-prices-work/", nameof(SiteGraphChecks.InternalLinks), "name an article of content/articles in the sample data (follow-up for workstream DAT)"),
        new("/learn/what-is-float-value/", nameof(SiteGraphChecks.InternalLinks), "name an article of content/articles in the sample data (follow-up for workstream DAT)"),

        // The sample prices do not fill a round of the game: the page then says so and stays out of search engines.
        new("/play/higher-or-lower/", nameof(CommonChecks.Robots), "give the sample data enough items with a picture and a daily close (follow-up for workstream DAT); HigherOrLowerPageTests cover the full page"),
        new("/play/higher-or-lower/", nameof(CommonChecks.Freshness), "the same: without a round there is no price date"),

        // An answer of this calculator is not indexed: only the page without a question is.
        new("/cs2/tools/what-if-you-had-bought/?", nameof(CommonChecks.Robots), "answers are noindex on purpose (TLS-021); a page without a stored state is expected to be indexable"),
        new("/cs2/tools/what-if-you-had-bought/?", nameof(CommonChecks.Title), "the title of an answer names the item and is not shown in search results"),
        new("/cs2/tools/what-if-you-had-bought/?", nameof(CommonChecks.Description), "the same for the description"),

        // Pages that differ from the playbook.
        new("/pricing/$", nameof(CommonChecks.Robots), "not indexed while billing is off (WEB-053); a page without a stored state is expected to be indexable"),
        new("/pricing/$", nameof(CommonChecks.Freshness), "the pricing page has no data and so no update time"),
        new("/play/higher-or-lower/$", nameof(CommonChecks.Robots), "not indexed while the prices give no full game, as with the sample data (WEB-060); a page without a stored state is expected to be indexable"),
        new("/play/higher-or-lower/$", nameof(CommonChecks.Freshness), "a game has no update time"),
        new("/$", nameof(CommonChecks.Freshness), "the home page shows no update time and sends no Last-Modified (WEB-008 follow-up)"),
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
