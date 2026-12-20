using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataQualityMonitorJob;

/// <summary>Each check with one value on each side of each threshold (task ING-048 step 4). No database.</summary>
[Collection(DataQualityMetricsSerialization.Name)]
public sealed class DataQualityChecksTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeDataQualityStore store = new();

    [Theory]
    [InlineData(179, null)]
    [InlineData(180, LogLevel.Warning)]
    [InlineData(719, LogLevel.Warning)]
    [InlineData(720, LogLevel.Critical)]
    public async Task A_connector_without_success_is_reported_at_three_and_twelve_intervals(int secondsSinceSuccess, LogLevel? expected)
    {
        store.Health["Skinport"] = Health("Skinport", lastSuccess: Now.AddSeconds(-secondsSinceSuccess));
        var check = StaleCheck(new EnabledConnector("Skinport", 60));

        var findings = await check.RunAsync(Now, CancellationToken.None);

        if (expected is null)
        {
            Assert.Empty(findings);
            return;
        }

        var finding = Assert.Single(findings);
        Assert.Equal(expected, finding.Severity);
        Assert.Equal("Skinport", finding.Subject);
        Assert.Equal(secondsSinceSuccess / 60m, finding.MeasuredValue);
    }

    [Fact]
    public async Task A_connector_that_never_succeeded_is_measured_from_its_first_job_run()
    {
        store.Health["Skinport"] = Health("Skinport", lastSuccess: null);
        store.FirstRuns["ConnectorPollingJob:Skinport"] = Now.AddSeconds(-720);

        var findings = await StaleCheck(new EnabledConnector("Skinport", 60)).RunAsync(Now, CancellationToken.None);

        Assert.Equal(LogLevel.Critical, Assert.Single(findings).Severity);
    }

    [Fact]
    public async Task A_connector_with_neither_success_nor_run_has_nothing_to_measure()
    {
        var findings = await StaleCheck(new EnabledConnector("Skinport", 60)).RunAsync(Now, CancellationToken.None);

        Assert.Empty(findings);
    }

    [Fact]
    public async Task A_disabled_connector_is_never_reported_by_any_connector_check()
    {
        store.Health["Waxpeer"] = Health("Waxpeer", lastSuccess: Now.AddDays(-30), fetched: 100, unmatched: 100, rejected: 100);
        var none = new FakeEnabledConnectorSource();

        Assert.Empty(await new StaleConnectorCheck(store, none, DataQualityOptionsFactory.Defaults()).RunAsync(Now, CancellationToken.None));
        Assert.Empty(await new IngestionOutlierCheck(store, none, DataQualityOptionsFactory.Defaults()).RunAsync(Now, CancellationToken.None));
        Assert.Empty(await new UnmatchedNamesCheck(store, none, DataQualityOptionsFactory.Defaults()).RunAsync(Now, CancellationToken.None));
    }

    [Fact]
    public async Task The_connector_gauge_holds_the_intervals_of_every_measured_connector_even_when_healthy()
    {
        store.Health["Skinport"] = Health("Skinport", lastSuccess: Now.AddSeconds(-30));
        var measurements = new Dictionary<string, double>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Name == DataQualityMetrics.ConnectorIntervalsName)
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, state) =>
        {
            foreach (var tag in tags)
            {
                if (tag.Key == DataQualityMetrics.ConnectorNameTag)
                {
                    measurements[(string)tag.Value!] = value;
                }
            }
        });
        listener.Start();

        await StaleCheck(new EnabledConnector("Skinport", 60)).RunAsync(Now, CancellationToken.None);
        listener.RecordObservableInstruments();

        Assert.Equal(0.5, measurements["Skinport"]);
    }

    [Theory]
    [InlineData(80, 100, null)]
    [InlineData(79, 100, LogLevel.Warning)]
    [InlineData(50, 100, LogLevel.Warning)]
    [InlineData(49, 100, LogLevel.Critical)]
    public async Task The_fresh_share_of_a_marketplace_is_reported_below_eighty_and_below_fifty_percent(long fresh, long total, LogLevel? expected)
    {
        store.Summaries.Add(new MarketplaceSummaryFreshnessRow("Skinport", "Skinport", total, fresh));
        var check = new FreshSummariesCheck(store, DataQualityOptionsFactory.Defaults(), Options.Create(new DataQualityFreshnessOptions()));

        var findings = await check.RunAsync(Now, CancellationToken.None);

        Assert.Equal(Now.AddMinutes(-360), store.FreshSinceUtc);
        // The marketplace is the whole data set here, so the overall finding repeats it.
        Assert.Equal(expected is null ? 0 : 2, findings.Count);
        Assert.All(findings, finding => Assert.Equal(expected, finding.Severity));
    }

    [Fact]
    public async Task The_overall_share_is_reported_even_when_one_marketplace_is_healthy()
    {
        store.Summaries.Add(new MarketplaceSummaryFreshnessRow("Skinport", "Skinport", 100, 100));
        store.Summaries.Add(new MarketplaceSummaryFreshnessRow("Waxpeer", "Waxpeer", 100, 40));
        var check = new FreshSummariesCheck(store, DataQualityOptionsFactory.Defaults(), Options.Create(new DataQualityFreshnessOptions()));

        var findings = await check.RunAsync(Now, CancellationToken.None);

        Assert.Contains(findings, finding => finding.Subject == "Waxpeer" && finding.Severity == LogLevel.Critical);
        Assert.Contains(findings, finding => finding.Subject == "All marketplaces" && finding.Severity == LogLevel.Warning && finding.MeasuredValue == 70m);
        Assert.DoesNotContain(findings, finding => finding.Subject == "Skinport");
    }

    [Theory]
    [InlineData(50, null)]
    [InlineData(51, LogLevel.Warning)]
    public async Task Rejected_observations_above_five_percent_of_the_fetched_are_reported(int rejected, LogLevel? expected)
    {
        store.Health["Skinport"] = Health("Skinport", lastSuccess: Now, fetched: 1000, rejected: rejected);
        var check = new IngestionOutlierCheck(store, new FakeEnabledConnectorSource(new EnabledConnector("Skinport", 60)), DataQualityOptionsFactory.Defaults());

        await AssertOneSidedAsync(check, expected);
    }

    [Theory]
    [InlineData(200, null)]
    [InlineData(201, LogLevel.Warning)]
    public async Task Unmatched_names_above_twenty_percent_of_the_fetched_are_reported(int unmatched, LogLevel? expected)
    {
        store.Health["Skinport"] = Health("Skinport", lastSuccess: Now, fetched: 1000, unmatched: unmatched);
        var check = new UnmatchedNamesCheck(store, new FakeEnabledConnectorSource(new EnabledConnector("Skinport", 60)), DataQualityOptionsFactory.Defaults());

        await AssertOneSidedAsync(check, expected);
    }

    [Fact]
    public async Task A_poll_that_fetched_nothing_has_no_rejected_or_unmatched_share()
    {
        store.Health["Skinport"] = Health("Skinport", lastSuccess: Now, fetched: 0, unmatched: 5, rejected: 5);
        var source = new FakeEnabledConnectorSource(new EnabledConnector("Skinport", 60));

        Assert.Empty(await new IngestionOutlierCheck(store, source, DataQualityOptionsFactory.Defaults()).RunAsync(Now, CancellationToken.None));
        Assert.Empty(await new UnmatchedNamesCheck(store, source, DataQualityOptionsFactory.Defaults()).RunAsync(Now, CancellationToken.None));
    }

    [Theory]
    [InlineData(10, 100, null)]
    [InlineData(11, 100, LogLevel.Warning)]
    [InlineData(0, 0, null)]
    public async Task Variants_with_an_excluded_ask_above_ten_percent_are_reported(long excluded, long variants, LogLevel? expected)
    {
        store.Coverage = new ReferenceAskCoverageRow(variants, excluded);
        var check = new ReferenceOutlierCheck(store, DataQualityOptionsFactory.Defaults(), Options.Create(new ReferencePriceJobOptions()));

        await AssertOneSidedAsync(check, expected);
        Assert.Equal(3, store.MinimumCurrentAsks);
        Assert.Equal(Now.AddMinutes(-360), store.OldestSeenAtUtc);
    }

    [Theory]
    [InlineData("Failed", null)]
    [InlineData("Failed,Failed", LogLevel.Warning)]
    [InlineData("Failed,Failed,Failed", LogLevel.Critical)]
    [InlineData("Failed,Succeeded,Failed", null)]
    [InlineData("Succeeded,Failed,Failed", null)]
    [InlineData("Failed,Failed,Skipped", LogLevel.Warning)]
    public async Task A_job_whose_newest_runs_all_failed_is_reported_at_two_and_three(string statuses, LogLevel? expected)
    {
        store.JobRuns.Add(new JobRunStatusRow("ReferencePriceJob", [.. statuses.Split(',').Select(Enum.Parse<JobRunStatus>)]));
        var check = new JobFailureCheck(store, DataQualityOptionsFactory.Defaults());

        var findings = await check.RunAsync(Now, CancellationToken.None);

        Assert.Equal(3, store.RequestedStatusCount);
        if (expected is null)
        {
            Assert.Empty(findings);
            return;
        }

        var finding = Assert.Single(findings);
        Assert.Equal(expected, finding.Severity);
        Assert.Equal("ReferencePriceJob", finding.Subject);
    }

    [Fact]
    public void Options_reject_critical_thresholds_that_are_looser_than_the_warning_thresholds()
    {
        var options = new DataQualityMonitorJobOptions { ConnectorCriticalIntervals = 2, FreshSummariesCriticalPercent = 90, JobFailureCriticalCount = 1 };

        var results = options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options)).ToList();

        Assert.Equal(3, results.Count);
    }

    private StaleConnectorCheck StaleCheck(params EnabledConnector[] connectors) =>
        new(store, new FakeEnabledConnectorSource(connectors), DataQualityOptionsFactory.Defaults());

    private static ConnectorHealthRow Health(string name, DateTime? lastSuccess, int fetched = 0, int unmatched = 0, int rejected = 0) =>
        new(name, lastSuccess, fetched, unmatched, rejected);

    private static async Task AssertOneSidedAsync(IDataQualityCheck check, LogLevel? expected)
    {
        var findings = await check.RunAsync(Now, CancellationToken.None);

        if (expected is null)
        {
            Assert.Empty(findings);
            return;
        }

        var finding = Assert.Single(findings);
        Assert.Equal(expected, finding.Severity);
        Assert.Equal(check.CheckName, finding.CheckName);
    }
}
