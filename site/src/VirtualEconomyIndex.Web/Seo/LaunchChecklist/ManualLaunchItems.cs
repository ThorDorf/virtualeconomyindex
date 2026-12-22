using VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>
/// The launch checklist (search playbook section 11.1) line by line, in the order of the playbook, and the parts a person
/// has to look at. Command output is operator text, so it is written here and not in resources.
/// </summary>
public static class ManualLaunchItems
{
    public static IReadOnlyList<LaunchChecklistLine> Lines { get; } =
    [
        // Phase 0, "Live".
        Checked("TransportSecurity", "The domain answers over TLS; www and HTTP redirect with one 301", HostRedirectCheck.CheckName),
        Checked("Normalisation", "Trailing-slash and lowercase normalisation, one hop", NormalisationCheck.CheckName),
        Checked("RobotsFile", "robots.txt matches section 4.5", RobotsFileCheck.CheckName),
        Checked("Sitemap", "The sitemap lists only existing, indexable, self-canonical URLs", SitemapCheck.CheckName),
        Manual("SearchConsole", "Search Console domain property verified; sitemap submitted", "Search Console, property virtualeconomyindex.com, Sitemaps report (task OWN-014)"),
        Manual("FirstPages", "First pages published: home, fee calculator, item pages, about, contact, legal pages, methodology hub", "open each page on the origin"),
        Checked("NotFound", "Unknown URL returns 404", NotFoundCheck.CheckName),
        Checked("NoCookie", "No public response sets a cookie", CacheAndCookieCheck.CheckName),

        // Phase 1, before cohort 1 opens.
        Manual("RedirectTable", "Redirect table exists and is consulted before a 404", "the integration test of SEO-006 is green on the released commit"),
        Checked("IndexNow", "IndexNow key file is reachable; a test submission returns 200 or 202 (--submit-indexnow)", IndexNowKeyCheck.CheckName),
        Manual("PageViewsAndCrawlers", "The page-view counter and the crawler table are filling", "/owner/status/ for page views; the table crawler_hits_daily for crawlers"),
        new("OutputCache", "Output cache active with or without a session", [CacheAndCookieCheck.CheckName], "that the second request is served from the cache: it carries an Age header"),
        Checked("ConditionalRequests", "Conditional requests return 304", ConditionalRequestCheck.CheckName),
        Manual("MaintenanceMode", "Maintenance mode returns 503 with Retry-After", "switch maintenance mode on for one request, or the integration test that proves it"),
        new("HomeStructuredData", "Organization and WebSite blocks on the home page validate", [HomeStructuredDataCheck.CheckName], "validation in the Rich Results Test or the Schema Markup Validator"),
        Manual("DefinitionOfDone", "Every template passes its definition of done and the Rich Results Test", "the crawl test of SEO-031 is green on the released commit; Rich Results Test per template"),
        Manual("Budgets", "Script and CSS budgets enforced; laboratory largest contentful paint under 1.8 seconds", "the build and budget tests of the released commit; a Lighthouse run per template"),
        Manual("Orphans", "Orphan report is zero for cohort 0", "the newest link graph report (LinkGraphJob)"),
        Manual("CohortZero", "Cohort 0 pages published", "--seo-cohorts list --pages 0 and the pages on the origin"),
        Manual("CohortOne", "Cohort 1 membership list generated, reviewed and stored", "docs/tasks/done/cohort-1-membership.md"),
        Manual("ProductTestBatch", "The 10-case Product test batch is selected and recorded", "docs/tasks/done/cohort-1-membership.md and StructuredData:CaseProduct"),
        Manual("IndexationLog", "Indexation log file created with its first row", "docs/tasks/done/indexation-log.md"),
    ];

    /// <summary>The services section 11.1 names below its lists as not part of launch; printed so nobody looks for them.</summary>
    public static LaunchChecklistLine Upgrades { get; } = Manual(
        "Upgrades", "Cloudflare, a staging host, Bing Webmaster Tools, the BigQuery export", "upgrade, MIN-6");

    private static LaunchChecklistLine Checked(string name, string line, string checkName) => new(name, line, [checkName], null);

    private static LaunchChecklistLine Manual(string name, string line, string manualPart) => new(name, line, [], manualPart);
}
