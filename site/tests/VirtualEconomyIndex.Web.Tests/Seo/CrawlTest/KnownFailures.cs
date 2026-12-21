namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// The only list of paths in this test. An entry excuses its failures; an entry that excuses nothing fails its fact, so
/// the list only shrinks. The task that fixes a page removes the page's entry.
/// </summary>
public static class KnownFailures
{
    public static readonly IReadOnlyList<KnownFailure> Entries = [];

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
