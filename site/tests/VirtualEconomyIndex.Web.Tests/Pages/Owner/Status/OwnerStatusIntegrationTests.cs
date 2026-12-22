using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

/// <summary><c>/owner/status/</c> against the sample database: each section shows its rows (WEB-058 step 5).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class OwnerStatusIntegrationTests : IClassFixture<OwnerStatusIntegrationTests.ResetAfterClass>, IAsyncLifetime
{
    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly DatabaseFixture fixture;

    public OwnerStatusIntegrationTests(DatabaseFixture fixture, ResetAfterClass resetAfterClass)
    {
        this.fixture = fixture;
        resetAfterClass.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync(
            "INSERT INTO job_state (job_name, has_pending_work, last_step_started_at_utc, last_step_finished_at_utc, consecutive_failure_count, last_summary, created_at_utc, updated_at_utc) "
            + "VALUES ('JobRunEndpoint', 0, @callStarted, @callFinished, 0, 'budget milliseconds=1000 of=45000 still-due=0', @now, @now)",
            ("@callStarted", NowUtc.AddMinutes(-20)),
            ("@callFinished", NowUtc.AddMinutes(-20).AddSeconds(2)),
            ("@now", NowUtc));
        await ExecuteAsync(
            "INSERT INTO job_state (job_name, has_pending_work, current_run_started_at_utc, last_step_started_at_utc, last_step_finished_at_utc, remaining_count, consecutive_failure_count, last_summary, created_at_utc, updated_at_utc) "
            + "VALUES ('IntegrationFailingJob', 1, @runStarted, @stepStarted, @stepFinished, 42, 3, 'integration failing summary', @now, @now)",
            ("@runStarted", NowUtc.AddHours(-2)),
            ("@stepStarted", NowUtc.AddMinutes(-7)),
            ("@stepFinished", NowUtc.AddMinutes(-7).AddSeconds(5)),
            ("@now", NowUtc));
        await ExecuteAsync(
            "INSERT INTO job_runs (created_at_utc, job_name, started_at_utc, finished_at_utc, status, processed_count, failed_count, summary, error_text, host_name) "
            + "VALUES (@now, 'IntegrationFailingJob', @started, @finished, 'Failed', 0, 1, 'integration failing summary', 'integration job error text', 'test-host')",
            ("@now", NowUtc),
            ("@started", NowUtc.AddMinutes(-7)),
            ("@finished", NowUtc.AddMinutes(-7).AddSeconds(5)));
        await ExecuteAsync(
            "INSERT INTO application_log (logged_at_utc, level, category, message, exception_text) "
            + "VALUES (@at, 'Error', 'Integration.Category', 'integration log message', 'integration exception text')",
            ("@at", NowUtc.AddMinutes(-3)));
        await ExecuteAsync(
            "INSERT INTO visit_counters (visit_date, source_key, visit_count) VALUES (@today, 'AllPageViews', 1234), (@yesterday, 'AllPageViews', 567), (@today, 'Email', 99), "
            + "(@today, 'VisitEntries', 40), (@today, 'VisitPages', 100), (@today, 'GamesStarted', 11), (@today, 'QuestionsAnswered', 88), "
            + "(@today, 'VisitEntries:Item', 30), (@yesterday, 'VisitEntries:Item', 5), (@today, 'VisitPages:Item', 50), (@today, 'VisitOpenedFrom:Item', 20)",
            ("@today", NowUtc.Date),
            ("@yesterday", NowUtc.Date.AddDays(-1)));
        await ExecuteAsync("DELETE FROM affiliate_clicks");
        const string insertClick =
            "INSERT INTO affiliate_clicks (created_at_utc, clicked_at_utc, marketplace_identifier, page_type, placement, is_affiliate_link, address_hash, device_class) "
            + "VALUES (@at, @at, (SELECT MIN(identifier) FROM marketplaces), 'Item', 'ComparisonTable', @isAffiliateLink, REPEAT('0', 64), 'Desktop')";
        await ExecuteAsync(insertClick, ("@at", NowUtc), ("@isAffiliateLink", false));
        await ExecuteAsync(insertClick, ("@at", NowUtc.AddDays(-1)), ("@isAffiliateLink", false));
        await ExecuteAsync(insertClick, ("@at", NowUtc.AddDays(-13)), ("@isAffiliateLink", true));
        await ExecuteAsync(insertClick, ("@at", NowUtc.AddDays(-20)), ("@isAffiliateLink", true));
        await ExecuteAsync(
            "UPDATE connector_health SET last_success_at_utc = @stale WHERE connector_name = (SELECT connector_name FROM (SELECT connector_name FROM connector_health ORDER BY connector_name LIMIT 1) AS first_connector)",
            ("@stale", NowUtc.AddHours(-3)));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Every_section_shows_its_rows()
    {
        using var host = CreateHost();
        using var client = host.CreateClient();
        var cookie = await OwnerStatusTestHost.SignInAsync(client);

        using var response = await OwnerStatusTestHost.GetWithCookieAsync(client, cookie);
        var document = await OwnerStatusTestHost.ParseAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(11, document.QuerySelectorAll("section h2").Length);
        var text = document.Body!.TextContent;

        // Last call, jobs (a job with a state row and one with only run rows).
        Assert.Contains("budget milliseconds=1000 of=45000 still-due=0", text, StringComparison.Ordinal);
        Assert.Contains("IntegrationFailingJob", text, StringComparison.Ordinal);
        Assert.Contains("CatalogueImportJob", text, StringComparison.Ordinal);
        Assert.Contains("ReferencePriceJob", text, StringComparison.Ordinal);
        Assert.Contains("integration failing summary", text, StringComparison.Ordinal);

        // Connector health, fresh share, log, failed steps.
        Assert.True(document.QuerySelectorAll("#connectors-heading ~ div tbody tr").Length > 0);
        Assert.True(document.QuerySelectorAll("#fresh-heading ~ div tbody tr").Length > 0);
        Assert.Contains("integration log message", text, StringComparison.Ordinal);
        Assert.Contains("integration exception text", text, StringComparison.Ordinal);
        Assert.Contains("integration job error text", text, StringComparison.Ordinal);

        // Page views: 14 days, the counted key only.
        var pageViewRows = document.QuerySelectorAll("#page-views-heading ~ div tbody tr");
        Assert.Equal(14, pageViewRows.Length);
        Assert.Contains("1,234", pageViewRows[^1].TextContent, StringComparison.Ordinal);
        Assert.Contains("567", pageViewRows[^2].TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("99", pageViewRows[^1].TextContent, StringComparison.Ordinal);

        Assert.Equal(["1,234", "40", "2.5", "11", "88"], pageViewRows[^1].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()));
        Assert.Equal(["567", "0", "none", "0", "0"], pageViewRows[^2].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()));
        var itemRow = document.QuerySelectorAll("#visit-page-types-heading ~ div tbody tr").Single(row => row.QuerySelector("th")!.TextContent.Trim() == "Items");
        Assert.Equal(["35", "50", "0.4"], itemRow.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()));

        // Clicks to marketplaces: the days of the page views only, so not the click of 20 days ago.
        var clickRow = Assert.Single(document.QuerySelectorAll("#outbound-clicks-heading ~ div tbody tr"));
        Assert.Equal(["3", "1"], clickRow.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()));

        // Database size, facts, process.
        Assert.Contains("application_log", document.QuerySelector("#database-size-heading ~ div")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("8.4", document.QuerySelector("#database-facts-heading ~ div")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("MB", document.QuerySelector("#process-heading ~ div")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_job_with_three_failures_and_a_missing_call_for_three_intervals_are_labelled_as_errors()
    {
        using var host = CreateHost();
        using var client = host.CreateClient();
        var cookie = await OwnerStatusTestHost.SignInAsync(client);

        using var response = await OwnerStatusTestHost.GetWithCookieAsync(client, cookie);
        var document = await OwnerStatusTestHost.ParseAsync(response);

        var jobRow = document.QuerySelectorAll("#jobs-heading ~ div tbody tr")
            .Single(row => row.TextContent.Contains("IntegrationFailingJob", StringComparison.Ordinal));
        Assert.Contains("Error", jobRow.QuerySelectorAll("td")[0].TextContent, StringComparison.Ordinal);

        // The last call ended 20 minutes before the sample time; the call interval is 300 seconds, so that is four intervals.
        var callRow = document.QuerySelector("#job-run-call-heading ~ div tbody tr")!;
        Assert.Contains("Error", callRow.QuerySelectorAll("td")[0].TextContent, StringComparison.Ordinal);

        var staleConnectorRows = document.QuerySelectorAll("#connectors-heading ~ div tbody tr")
            .Where(row => row.QuerySelectorAll("td")[0].TextContent.Contains("Error", StringComparison.Ordinal))
            .ToList();
        Assert.Single(staleConnectorRows);
    }

    [Fact]
    public async Task A_recent_call_is_labelled_ok()
    {
        await ExecuteAsync(
            "UPDATE job_state SET last_step_started_at_utc = @started, last_step_finished_at_utc = @finished WHERE job_name = 'JobRunEndpoint'",
            ("@started", NowUtc.AddMinutes(-1)),
            ("@finished", NowUtc.AddMinutes(-1).AddSeconds(2)));
        using var host = CreateHost();
        using var client = host.CreateClient();
        var cookie = await OwnerStatusTestHost.SignInAsync(client);

        using var response = await OwnerStatusTestHost.GetWithCookieAsync(client, cookie);
        var document = await OwnerStatusTestHost.ParseAsync(response);

        var callRow = document.QuerySelector("#job-run-call-heading ~ div tbody tr")!;
        Assert.Contains("OK", callRow.QuerySelectorAll("td")[0].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_reader_holds_to_its_statement_budget_and_reads_the_sample_rows()
    {
        using var host = CreateHost();
        await using var provider = host.Factory.Services.CreateAsyncScope();
        var reader = provider.ServiceProvider.GetRequiredService<IOwnerStatusReader>();

        var before = await ReadSelectCountAsync();
        var report = await reader.ReadAsync(CancellationToken.None);
        var after = await ReadSelectCountAsync();

        Assert.True(after - before <= OwnerStatusReader.MaximumStatementCount, $"The reader ran {after - before} statements.");
        Assert.Equal(NowUtc, report.ReadAtUtc);
        Assert.Equal(NowUtc.AddMinutes(-20), report.JobRunCall.StartedAtUtc);
        Assert.Contains(report.Jobs, job => job is { JobName: "IntegrationFailingJob", ConsecutiveFailureCount: 3, RemainingCount: 42, HasPendingWork: true, LastStepStatus: "Failed" });
        Assert.Contains(report.Jobs, job => job.JobName == "CatalogueImportJob" && job.LastStepStatus == "Succeeded");
        Assert.NotEmpty(report.Connectors);
        Assert.NotEmpty(report.FreshShares);
        Assert.Single(report.LogRows);
        Assert.Single(report.FailedStepRows);
        Assert.Equal(14, report.PageViews!.Count);
        Assert.Contains(report.TableSizes, table => table.TableName == "job_state");
        Assert.StartsWith("8.4", report.DatabaseFacts.Version, StringComparison.Ordinal);
        Assert.True(report.Process.WorkingSetBytes > 0);
    }

    [Fact]
    public async Task Page_views_are_omitted_when_the_table_does_not_exist()
    {
        await ExecuteAsync("RENAME TABLE visit_counters TO visit_counters_renamed_by_test");
        try
        {
            using var host = CreateHost();
            await using var provider = host.Factory.Services.CreateAsyncScope();
            var reader = provider.ServiceProvider.GetRequiredService<IOwnerStatusReader>();

            var report = await reader.ReadAsync(CancellationToken.None);

            Assert.Null(report.PageViews);
        }
        finally
        {
            await ExecuteAsync("RENAME TABLE visit_counters_renamed_by_test TO visit_counters");
        }
    }

    private OwnerStatusTestHost CreateHost() => new(connectionString: fixture.ConnectionString, timeProvider: fixture.TimeProvider);

    private async Task ExecuteAsync(string statement, params (string Name, object Value)[] parameters)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test statements are literals in this file; values go through parameters.
        command.CommandText = statement;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// The SELECT statements run so far in this test's own database, from performance_schema. The server is shared by
    /// every test of the process (TestMySqlServer), so the global Com_select counter would also count other tests'
    /// statements. This query runs without a default database, so it does not count itself.
    /// </summary>
    private async Task<long> ReadSelectCountAsync()
    {
        var builder = new MySqlConnectionStringBuilder(fixture.ConnectionString);
        var databaseName = builder.Database;
        builder.Database = string.Empty;
        await using var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COALESCE(SUM(count_star), 0) FROM performance_schema.events_statements_summary_by_digest "
            + "WHERE schema_name = @databaseName AND digest_text LIKE 'SELECT%'";
        command.Parameters.AddWithValue("@databaseName", databaseName);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    /// <summary>Loads the sample data again when the class has finished, so the next class sees it unchanged.</summary>
    public sealed class ResetAfterClass : IAsyncLifetime
    {
        public DatabaseFixture? Fixture { get; set; }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            if (Fixture is not null)
            {
                await Fixture.ResetAsync();
            }
        }
    }
}
