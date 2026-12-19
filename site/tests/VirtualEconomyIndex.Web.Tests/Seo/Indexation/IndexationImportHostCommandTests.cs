using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Indexation;

namespace VirtualEconomyIndex.Web.Tests.Seo.Indexation;

/// <summary>Argument parsing, output and refusals of <see cref="IndexationImportHostCommand"/> on a fake store.</summary>
public sealed class IndexationImportHostCommandTests
{
    private const string Monday = "2027-01-04";

    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 15, TimeSpan.Zero);

    private readonly FakeIndexationCheckStore store = new();

    private async Task<(int ExitCode, string Output)> RunAsync(params string[] arguments)
    {
        var options = Options.Create(new IndexationDecisionOptions
        {
            RequiredIndexedPercent = 70,
            MinimumCohortAgeDays = 14,
            MaximumCrawledNotIndexedPercent = 20,
            StallIndexedPercent = 40,
            StallCrawledNotIndexedPercent = 30,
            StallAfterDays = 28,
        });
        var command = new IndexationImportHostCommand(store, options, new FakeTimeProvider(Now));
        using var output = new StringWriter();
        var exitCode = await command.RunAsync(arguments, output, CancellationToken.None);
        return (exitCode, output.ToString());
    }

    private static string[] Valid(params string[] extra) =>
        ["1", Monday, "--submitted", "300", "--indexed", "240", "--crawled-not-indexed", "30", "--discovered-not-indexed", "30", .. extra];

    [Fact]
    public async Task Without_confirm_the_decided_row_is_printed_and_nothing_is_written()
    {
        var (exitCode, output) = await RunAsync(Valid());

        Assert.Equal(0, exitCode);
        Assert.Empty(store.Writes);
        Assert.Contains("indexed share 0.8000", output, StringComparison.Ordinal);
        Assert.Contains("decision Hold", output, StringComparison.Ordinal);
        Assert.Contains("| 2027-01-04 | 1 | 300 | 240 | 30 | 30 | 0.8000 | 0.1000 | 28 | Hold |", output, StringComparison.Ordinal);
        Assert.Contains("Nothing was written", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task With_confirm_the_row_is_written_and_all_checks_open_the_next_cohort()
    {
        var (exitCode, _) = await RunAsync(Valid("--core-web-vitals", "pass", "--search-engine-update", "pass", "--note", "first | check", "--confirm"));

        Assert.Equal(0, exitCode);
        var (entry, nowUtc) = Assert.Single(store.Writes);
        Assert.Equal(Now.UtcDateTime, nowUtc);
        Assert.Equal(IndexationCheckSourceName.ManualEntry, entry.SourceName);
        Assert.Equal(28, entry.CohortAgeDays);
        Assert.Equal(true, entry.PassesCoreWebVitals);
        Assert.Equal("first | check", entry.Note);
        Assert.Null(entry.PassesLinkGraphCheck);
        Assert.Equal(IndexationCheckDecision.Hold, entry.Decision);
    }

    [Fact]
    public async Task An_existing_row_supplies_the_copied_columns_and_the_hand_entered_values_that_are_not_given()
    {
        store.Rows.Add(new IndexationCheckEntry(
            1, new DateOnly(2027, 1, 4), IndexationCheckSourceName.UrlInspection, 300, 180, 60, 60, 0.6m, 0.2m,
            200, 120, 28, 0.001m, 180, true, true, null, false, IndexationCheckDecision.Hold, "worker"));

        var (exitCode, _) = await RunAsync(Valid("--search-engine-update", "pass", "--confirm"));

        Assert.Equal(0, exitCode);
        var entry = Assert.Single(store.Writes).Entry;
        Assert.Equal(200, entry.SpotCheckPageCount);
        Assert.Equal(120, entry.SpotCheckIndexedPageCount);
        Assert.Equal(0.001m, entry.CrawlerErrorShare);
        Assert.Equal(180, entry.MedianCrawlerResponseMilliseconds);
        Assert.Equal(true, entry.PassesLinkGraphCheck);
        Assert.Equal(true, entry.PassesCoreWebVitals);
        Assert.Equal("worker", entry.Note);
        Assert.Equal(IndexationCheckDecision.OpenNextCohort, entry.Decision);
        Assert.True(entry.PassesAllChecks);
    }

    [Theory]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "301", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "-1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("1", Monday, "--submitted", "-5", "--indexed", "0", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "301", "--discovered-not-indexed", "0")]
    [InlineData("1", "2027-01-05", "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("1", "04.01.2027", "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("0", Monday, "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0")]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "x", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0", "--core-web-vitals", "maybe")]
    [InlineData("1", Monday, "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0", "--unknown", "1")]
    [InlineData("1", Monday, "--submitted", "300", "--submitted", "300", "--indexed", "1", "--crawled-not-indexed", "0", "--discovered-not-indexed", "0")]
    [InlineData("--confirm")]
    public async Task Wrong_arguments_return_2_and_write_nothing(params string[] arguments)
    {
        var (exitCode, output) = await RunAsync([.. arguments, "--confirm"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(store.Writes);
        Assert.Contains("Usage:", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_cohort_is_refused()
    {
        var (exitCode, output) = await RunAsync(["9", .. Valid()[1..], "--confirm"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("Refused:", output, StringComparison.Ordinal);
        Assert.Empty(store.Writes);
    }

    [Fact]
    public async Task A_cohort_that_was_never_opened_is_refused()
    {
        var (exitCode, output) = await RunAsync(["2", .. Valid()[1..], "--confirm"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("not been opened", output, StringComparison.Ordinal);
        Assert.Empty(store.Writes);
    }

    [Fact]
    public async Task A_check_date_before_the_cohort_opened_is_refused()
    {
        var (exitCode, _) = await RunAsync(["1", "2026-11-30", .. Valid()[2..], "--confirm"]);

        Assert.Equal(1, exitCode);
        Assert.Empty(store.Writes);
    }
}
