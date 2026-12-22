namespace VirtualEconomyIndex.Web.Tests.Seo.Cohorts;

/// <summary><c>--seo-cohorts</c> on the sample data set without <c>--confirm</c>: listing, and no row changes.</summary>
[Trait("Category", "Integration")]
public sealed class CohortsHostCommandReadIntegrationTests(CohortsDatabase database) : IClassFixture<CohortsDatabase>
{
    [Fact]
    public async Task List_prints_one_line_per_cohort()
    {
        var (exitCode, lines) = await database.RunAsync("list");

        Assert.Equal(0, exitCode);
        Assert.True(lines.Length >= 6, "The five cohorts of the plan and at least one cohort of a single game are listed.");
        Assert.StartsWith("90\tOpen\t5000\t", lines[5], StringComparison.Ordinal);
        Assert.Contains(lines, line => line.StartsWith("94\tPlanned\t500\t0\t", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("96\tPlanned\t5000\t0\t", StringComparison.Ordinal));
        Assert.StartsWith("1\tOpen\t300\t20\t", lines[0], StringComparison.Ordinal);
        Assert.Equal(["2\tPlanned\t1500\t0\t0.0000\t-", "3\tPlanned\t5000\t0\t0.0000\t-"], lines[1..3]);
    }

    [Fact]
    public async Task List_pages_of_cohort_1_prints_its_20_sample_pages()
    {
        var (exitCode, lines) = await database.RunAsync("list", "--pages", "1");

        Assert.Equal(0, exitCode);
        Assert.Equal(20, lines.Length);
        Assert.All(lines, line => Assert.Equal(4, line.Split('\t').Length));
        Assert.Equal(20, lines.Select(line => line.Split('\t')[0]).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task List_pages_of_a_planned_cohort_previews_candidates_without_a_cohort()
    {
        var (exitCode, lines) = await database.RunAsync("list", "--pages", "2");
        var (_, cohortOneLines) = await database.RunAsync("list", "--pages", "1");

        Assert.Equal(0, exitCode);
        Assert.True(lines.Length <= 1500);
        Assert.Empty(lines.Intersect(cohortOneLines, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Without_confirm_no_row_changes()
    {
        var before = await database.ReadRowsAsync();
        var (_, pageLines) = await database.RunAsync("list", "--pages", "1");
        var indexablePath = pageLines[0].Split('\t')[0];

        var (openExitCode, openLines) = await database.RunAsync("open", "2");
        var (closeExitCode, closeLines) = await database.RunAsync("close", "1");
        var (pruneExitCode, pruneLines) = await database.RunAsync("prune", indexablePath, "FailedDataQuality");

        Assert.Equal(1, openExitCode);
        Assert.Contains(openLines, line => line.Contains("Cohort 1 is Open", StringComparison.Ordinal));
        Assert.Equal(0, closeExitCode);
        Assert.Contains(closeLines, line => line.StartsWith("Would change cohort 1", StringComparison.Ordinal));
        Assert.Equal(0, pruneExitCode);
        Assert.Contains(pruneLines, line => line.StartsWith("Would change page " + indexablePath, StringComparison.Ordinal));
        Assert.Equal(before, await database.ReadRowsAsync());
    }
}
