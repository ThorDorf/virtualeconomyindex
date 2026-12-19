using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.Indexation;

/// <summary><c>--seo-indexation-import</c> on the sample <c>indexation_checks</c> row of cohort 1.</summary>
[Trait("Category", "Integration")]
public sealed class IndexationImportHostCommandIntegrationTests(IndexationDatabase database) : IClassFixture<IndexationDatabase>
{
    [Fact]
    public async Task Import_replaces_the_source_keeps_the_worker_columns_and_is_idempotent()
    {
        var sample = await database.ReadSampleRowAsync();
        Assert.Equal(IndexationCheckSourceName.UrlInspection, sample.SourceName);
        var date = sample.CheckDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        string[] arguments =
        [
            "1", date, "--submitted", "20", "--indexed", "18", "--crawled-not-indexed", "1", "--discovered-not-indexed", "1",
            "--core-web-vitals", "pass", "--search-engine-update", "pass", "--note", "Typed from the report",
        ];

        var beforeDryRun = await database.ReadRowsAsync();
        var (dryRunExitCode, dryRunOutput) = await database.RunAsync(arguments);
        Assert.Equal(0, dryRunExitCode);
        Assert.Contains("Nothing was written", dryRunOutput, StringComparison.Ordinal);
        Assert.Equal(beforeDryRun, await database.ReadRowsAsync());

        var (firstExitCode, _) = await database.RunAsync([.. arguments, "--confirm"]);
        Assert.Equal(0, firstExitCode);
        var afterFirst = await database.ReadRowsAsync();
        var imported = await database.ReadSampleRowAsync();

        Assert.Single(afterFirst);
        Assert.Equal(IndexationCheckSourceName.ManualEntry, imported.SourceName);
        Assert.Equal(20, imported.SubmittedPageCount);
        Assert.Equal(18, imported.IndexedPageCount);
        Assert.Equal(0.9m, imported.IndexedShare);
        Assert.Equal(sample.CrawlerErrorShare, imported.CrawlerErrorShare);
        Assert.Equal(sample.MedianCrawlerResponseMilliseconds, imported.MedianCrawlerResponseMilliseconds);
        Assert.Equal(sample.PassesLinkGraphCheck, imported.PassesLinkGraphCheck);
        Assert.InRange(imported.CohortAgeDays, 0, 13);
        Assert.Equal(true, imported.PassesCoreWebVitals);
        Assert.Equal("Typed from the report", imported.Note);
        Assert.Equal(IndexationCheckDecision.Hold, imported.Decision);
        Assert.False(imported.PassesAllChecks);

        var (secondExitCode, _) = await database.RunAsync([.. arguments, "--confirm"]);
        Assert.Equal(0, secondExitCode);
        Assert.Equal(afterFirst, await database.ReadRowsAsync());
    }
}
