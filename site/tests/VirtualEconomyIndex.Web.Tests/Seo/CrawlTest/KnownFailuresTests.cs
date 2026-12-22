namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

public sealed class KnownFailuresTests
{
    private const string Rule = nameof(CommonChecks.Title);

    private static readonly CrawlFailure Failure = new("/cs2/items/ak-47-redline/", Rule, "10 characters");

    [Fact]
    public void An_entry_excuses_the_failures_of_its_rule_below_its_prefix()
    {
        Assert.Empty(KnownFailures.Unexplained(Rule, [Failure], [new KnownFailure("/cs2/items/", Rule, "WEB-020")]));
        Assert.Empty(KnownFailures.Unexplained(Rule, [Failure], [new KnownFailure("/cs2/items/ak-47-redline/$", Rule, "WEB-020")]));
    }

    [Theory]
    [InlineData("/cs2/cases/", Rule)]
    [InlineData("/cs2/items/$", Rule)]
    [InlineData("/cs2/items/", nameof(CommonChecks.Images))]
    public void Any_other_entry_does_not_excuse_the_failure(string pathPrefix, string rule)
    {
        Assert.Contains(Failure.ToString(), KnownFailures.Unexplained(Rule, [Failure], [new KnownFailure(pathPrefix, rule, "WEB-020")]));
    }

    [Fact]
    public void An_entry_that_excuses_nothing_is_reported_for_its_own_rule_only()
    {
        KnownFailure[] entries = [new("/cs2/items/", Rule, "WEB-020")];

        Assert.Contains("remove its entry", Assert.Single(KnownFailures.Unexplained(Rule, [], entries)), StringComparison.Ordinal);
        Assert.Empty(KnownFailures.Unexplained(nameof(CommonChecks.Images), [], entries));
    }

    [Fact]
    public void Every_entry_names_an_existing_rule_and_its_follow_up()
    {
        var rules = new[] { typeof(CommonChecks), typeof(PageTypeChecks), typeof(SiteGraphChecks) }
            .SelectMany(type => type.GetMethods())
            .Where(method => method.ReturnType == typeof(IReadOnlyList<CrawlFailure>))
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(KnownFailures.Entries, entry =>
        {
            Assert.Contains(entry.Rule, rules);
            Assert.StartsWith("/", entry.PathPrefix, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(entry.FollowUp));
        });
    }
}
