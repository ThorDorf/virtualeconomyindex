using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Cohorts;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

namespace VirtualEconomyIndex.Web.Tests.Seo.Cohorts;

/// <summary>Argument parsing, output and every refusal of <see cref="CohortsHostCommand"/> on a fake store.</summary>
public sealed class CohortsHostCommandTests
{
    private const string IndexablePath = "/cs2/items/ak-47-redline/";
    private const string NoIndexPath = "/cs2/items/ak-47-safari-mesh/";
    private const string PrunedPath = "/cs2/items/awp-asiimov/";

    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 15, 500, TimeSpan.Zero);

    private readonly FakeCohortStore store = new();

    public CohortsHostCommandTests()
    {
        store.PageStates[IndexablePath] = new CohortPageState(IndexablePath, IndexState.Indexable, null, null);
        store.PageStates[NoIndexPath] = new CohortPageState(NoIndexPath, IndexState.NoIndex, null, null);
        store.PageStates[PrunedPath] = new CohortPageState(PrunedPath, IndexState.NoIndex, Now.UtcDateTime.AddDays(-3), PruneReason.FailedDataQuality);
    }

    private async Task<(int ExitCode, string Output)> RunAsync(params string[] arguments)
    {
        var command = new CohortsHostCommand(store, new FakeTimeProvider(Now), Options.Create(new CohortReleaseOptions()));
        using var output = new StringWriter();
        var exitCode = await command.RunAsync(arguments, output, CancellationToken.None);
        return (exitCode, output.ToString());
    }

    private static string[] Lines(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToArray();

    [Fact]
    public void The_name_is_seo_cohorts()
    {
        Assert.Equal("seo-cohorts", new CohortsHostCommand(store, TimeProvider.System, Options.Create(new CohortReleaseOptions())).Name);
    }

    [Theory]
    [InlineData]
    [InlineData("unknown")]
    [InlineData("list", "extra")]
    [InlineData("list", "--confirm")]
    [InlineData("list", "--pages")]
    [InlineData("list", "--pages", "one")]
    [InlineData("list", "--pages", "0")]
    [InlineData("list", "--unknown-flag")]
    [InlineData("open")]
    [InlineData("open", "two")]
    [InlineData("open", "-2")]
    [InlineData("open", "2", "3")]
    [InlineData("open", "2", "--confirm", "--confirm")]
    [InlineData("close")]
    [InlineData("close", "1", "--ignore-link-graph")]
    [InlineData("prune", IndexablePath)]
    [InlineData("prune", IndexablePath, "NoReason")]
    [InlineData("prune", IndexablePath, "faileddataquality")]
    [InlineData("prune", IndexablePath, "0")]
    public async Task Wrong_arguments_print_the_usage_and_return_2(params string[] arguments)
    {
        var (exitCode, output) = await RunAsync(arguments);

        Assert.Equal(CohortsHostCommand.WrongArgumentsExitCode, exitCode);
        Assert.Contains("Usage: --seo-cohorts", output, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);
    }

    [Fact]
    public async Task List_prints_one_tab_separated_line_per_cohort()
    {
        var (exitCode, output) = await RunAsync("list");

        Assert.Equal(0, exitCode);
        Assert.Equal(
            ["1\tOpen\t300\t20\t0.6000\t2026-12-18", "2\tPlanned\t1500\t0\t0.0000\t-", "3\tPlanned\t5000\t0\t0.0000\t-"],
            Lines(output));
    }

    [Fact]
    public async Task List_pages_prints_path_page_type_demand_score_and_inbound_link_count()
    {
        store.Pages[1] =
        [
            new CohortPage("/cs2/rifles/", PageType.ItemList, null, 8),
            new CohortPage(IndexablePath, PageType.Item, 0.75m, null),
        ];

        var (exitCode, output) = await RunAsync("list", "--pages", "1");

        Assert.Equal(0, exitCode);
        Assert.Equal(["/cs2/rifles/\tItemList\t-\t8", $"{IndexablePath}\tItem\t0.750000\t-"], Lines(output));
    }

    [Fact]
    public async Task List_pages_of_an_unknown_cohort_is_refused()
    {
        var (exitCode, output) = await RunAsync("list", "--pages", "9");

        Assert.Equal(CohortsHostCommand.RefusedExitCode, exitCode);
        Assert.Contains("Cohort 9 does not exist", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Open_without_confirm_prints_the_change_and_writes_nothing()
    {
        store.Cohorts[0] = store.Cohorts[0] with { Status = ReleaseCohortStatus.Closed };

        var (exitCode, output) = await RunAsync("open", "2");

        Assert.Equal(0, exitCode);
        Assert.Contains("Would change cohort 2: Planned -> Open", output, StringComparison.Ordinal);
        Assert.Contains("--confirm", output, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);
    }

    [Fact]
    public async Task Open_with_confirm_sets_open_and_the_opening_time_from_the_time_provider()
    {
        store.Cohorts[0] = store.Cohorts[0] with { Status = ReleaseCohortStatus.Closed };

        var (exitCode, output) = await RunAsync("open", "2", "--confirm");

        Assert.Equal(0, exitCode);
        Assert.Contains("Changed cohort 2", output, StringComparison.Ordinal);
        var change = Assert.Single(store.StatusChanges);
        Assert.Equal((short)2, change.CohortNumber);
        Assert.Equal(ReleaseCohortStatus.Open, change.Status);
        Assert.Equal(new DateTime(2027, 1, 4, 9, 30, 15, DateTimeKind.Utc), change.OpenedAtUtc);
    }

    [Theory]
    [InlineData("9", "Cohort 9 does not exist")]
    [InlineData("1", "only a Planned cohort can be opened")]
    [InlineData("3", "Lower cohorts are still Planned: 2")]
    [InlineData("2", "Cohort 1 is Open")]
    public async Task Open_is_refused_by_the_cohort_order(string cohortNumber, string expectedReason)
    {
        var (exitCode, output) = await RunAsync("open", cohortNumber, "--confirm");

        Assert.Equal(CohortsHostCommand.RefusedExitCode, exitCode);
        Assert.Contains("Refused:", output, StringComparison.Ordinal);
        Assert.Contains(expectedReason, output, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);
    }

    [Fact]
    public async Task The_cohort_of_one_game_blocks_no_other_cohort_and_changes_only_by_its_own_number()
    {
        store.Cohorts.Add(new CohortSummary(90, ReleaseCohortStatus.Open, 5000, 40, 0m, Now.UtcDateTime));

        Assert.Equal(0, (await RunAsync("close", "1", "--confirm")).ExitCode);
        store.Cohorts[0] = store.Cohorts[0] with { Status = ReleaseCohortStatus.Closed };
        Assert.Equal(0, (await RunAsync("open", "2", "--confirm")).ExitCode);
        Assert.Equal([(short)1, (short)2], store.StatusChanges.Select(change => change.CohortNumber));

        // The pilot cohort itself opens while a lower cohort is planned and another is open.
        store.Cohorts[^1] = store.Cohorts[^1] with { Status = ReleaseCohortStatus.Planned };
        store.Cohorts[0] = store.Cohorts[0] with { Status = ReleaseCohortStatus.Open };
        Assert.Equal(0, (await RunAsync("open", "90", "--confirm")).ExitCode);
        Assert.Equal((short)90, store.StatusChanges[^1].CohortNumber);
    }

    [Theory]
    [InlineData(false, "The newest link graph check failed")]
    [InlineData(null, "No link graph report exists")]
    public async Task Open_is_refused_when_the_link_graph_check_did_not_pass(bool? check, string expectedReason)
    {
        store.Cohorts[0] = store.Cohorts[0] with { Status = ReleaseCohortStatus.Closed };
        store.NewestLinkGraphCheck = check;

        var (exitCode, output) = await RunAsync("open", "2", "--confirm");

        Assert.Equal(CohortsHostCommand.RefusedExitCode, exitCode);
        Assert.Contains(expectedReason, output, StringComparison.Ordinal);
        Assert.Contains("--ignore-link-graph", output, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);
    }

    [Fact]
    public async Task Ignore_link_graph_overrides_a_failed_check_with_a_warning()
    {
        store.Cohorts[0] = store.Cohorts[0] with { Status = ReleaseCohortStatus.Closed };
        store.NewestLinkGraphCheck = false;

        var (exitCode, output) = await RunAsync("open", "--ignore-link-graph", "2", "--confirm");

        Assert.Equal(0, exitCode);
        Assert.Contains("Warning:", output, StringComparison.Ordinal);
        Assert.Single(store.StatusChanges);
    }

    [Fact]
    public async Task Close_without_confirm_writes_nothing_and_with_confirm_sets_closed_keeping_the_opening_time()
    {
        var (dryExitCode, dryOutput) = await RunAsync("close", "1");
        Assert.Equal(0, dryExitCode);
        Assert.Contains("Would change cohort 1: Open -> Closed", dryOutput, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);

        var (exitCode, _) = await RunAsync("close", "1", "--confirm");

        Assert.Equal(0, exitCode);
        var change = Assert.Single(store.StatusChanges);
        Assert.Equal(((short)1, ReleaseCohortStatus.Closed, (DateTime?)null), change);
    }

    [Theory]
    [InlineData("2", "only an Open cohort can be closed")]
    [InlineData("9", "Cohort 9 does not exist")]
    public async Task Close_is_refused_unless_the_cohort_is_open(string cohortNumber, string expectedReason)
    {
        var (exitCode, output) = await RunAsync("close", cohortNumber, "--confirm");

        Assert.Equal(CohortsHostCommand.RefusedExitCode, exitCode);
        Assert.Contains(expectedReason, output, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);
    }

    [Fact]
    public async Task Prune_without_confirm_writes_nothing_and_with_confirm_prunes_with_the_reason_and_time()
    {
        var (dryExitCode, dryOutput) = await RunAsync("prune", IndexablePath, "IndexedWithoutClicks");
        Assert.Equal(0, dryExitCode);
        Assert.Contains($"Would change page {IndexablePath}: Indexable -> NoIndex", dryOutput, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);

        var (exitCode, _) = await RunAsync("prune", IndexablePath, "IndexedWithoutClicks", "--confirm");

        Assert.Equal(0, exitCode);
        var prune = Assert.Single(store.Prunes);
        Assert.Equal((IndexablePath, PruneReason.IndexedWithoutClicks, new DateTime(2027, 1, 4, 9, 30, 15, DateTimeKind.Utc)), prune);
    }

    [Theory]
    [InlineData("/cs2/items/unknown/", "No page has the path")]
    [InlineData(NoIndexPath, "only an Indexable page can be pruned")]
    [InlineData(PrunedPath, "already pruned")]
    public async Task Prune_is_refused_unless_the_page_is_indexable_and_not_pruned(string urlPath, string expectedReason)
    {
        var (exitCode, output) = await RunAsync("prune", urlPath, "FailedDataQuality", "--confirm");

        Assert.Equal(CohortsHostCommand.RefusedExitCode, exitCode);
        Assert.Contains(expectedReason, output, StringComparison.Ordinal);
        Assert.Equal(0, store.WriteCount);
    }
}
