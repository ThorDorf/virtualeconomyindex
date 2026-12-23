using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.ClickReport;

/// <summary>The command against MySQL 8.4 with clicks in January 2027 and one second outside each end of the month.</summary>
[Trait("Category", "Integration")]
public sealed class AffiliateClickReportIntegrationTests : IAsyncLifetime, IDisposable
{
    private const string SeedSql = """
            INSERT INTO marketplaces (identifier, created_at_utc, connector_name, slug, name, website_url, marketplace_type, quote_currency_identifier, is_enabled, is_displayed, includes_in_reference_price, allows_api_redistribution, permission_status, sort_order)
            VALUES (901, '2026-01-01 00:00:00', 'Alpha', 'alpha', 'Alpha', 'https://alpha.example.test/', 'PeerToPeer', 1, 1, 1, 0, 0, 'NotAsked', 1),
                   (902, '2026-01-01 00:00:00', 'Beta', 'beta', 'Beta', 'https://beta.example.test/', 'PeerToPeer', 1, 1, 1, 0, 0, 'NotAsked', 2);
            INSERT INTO affiliate_clicks (created_at_utc, clicked_at_utc, marketplace_identifier, is_affiliate_link, placement, page_type, country_code, device_class, address_hash)
            VALUES ('2027-01-01 00:00:00', '2026-12-31 23:59:59', 901, 1, 'ComparisonTable', 'Item', NULL, 'Desktop', REPEAT('a', 64)),
                   ('2027-01-01 00:00:00', '2027-01-01 00:00:00', 901, 1, 'ComparisonTable', 'Item', NULL, 'Desktop', REPEAT('a', 64)),
                   ('2027-01-01 00:00:00', '2027-01-01 10:00:00', 901, 1, 'ComparisonTable', 'Item', 'DK', 'Mobile', REPEAT('a', 64)),
                   ('2027-01-01 00:00:00', '2027-01-01 11:00:00', 901, 0, 'Newsletter', 'Unknown', 'DK', 'Desktop', REPEAT('b', 64)),
                   ('2027-01-01 00:00:00', '2027-01-31 23:59:59', 901, 1, 'ItemSummary', 'Variant', NULL, 'Desktop', REPEAT('a', 64)),
                   ('2027-01-01 00:00:00', '2027-02-01 00:00:00', 901, 1, 'ComparisonTable', 'Item', NULL, 'Desktop', REPEAT('a', 64)),
                   ('2027-01-01 00:00:00', '2027-01-15 12:00:00', 902, 0, 'MarketplaceProfile', 'Marketplace', NULL, 'Tablet', REPEAT('b', 64));
        """;

    private string connectionString = string.Empty;

    private HostingWebApplicationFactory factory = null!;

    public async Task InitializeAsync()
    {
        connectionString = await TestMySqlServer.CreateDatabaseAsync("affiliate_click_report");
        factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = "true",
            ["Affiliates:ClickReport:OfferThreshold"] = "3",
        });
        using var warmUp = factory.CreateClient();

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(SeedSql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync() => await TestMySqlServer.DropDatabaseAsync(connectionString);

    public void Dispose() => factory?.Dispose();

    [Fact]
    public async Task The_command_reports_the_month_and_the_summary_agrees()
    {
        var expected = await File.ReadAllTextAsync(Path.Combine(
            RepositoryPaths.SiteDirectory(), "tests", "VirtualEconomyIndex.Web.Tests", "Features", "Affiliates", "ClickReport", "expected-clicks-2027-01.csv"));

        var (exitCode, output, _) = await RunAsync("--month", "2027-01");

        Assert.Equal(AffiliateClickReportCommand.SuccessExitCode, exitCode);
        Assert.Equal(expected.ReplaceLineEndings("\n"), output);
        Assert.DoesNotContain("address_hash", output, StringComparison.Ordinal);
        Assert.DoesNotContain(new string('a', 64), output, StringComparison.Ordinal);

        var (_, onlyBeta, _) = await RunAsync("--marketplace", "beta", "--month", "2027-01");
        Assert.Contains("beta,total,clicks,1\n", onlyBeta, StringComparison.Ordinal);
        Assert.DoesNotContain("alpha", onlyBeta, StringComparison.Ordinal);

        var (unknownExitCode, unknownOutput, error) = await RunAsync("--month", "2027-01", "--marketplace", "missing");
        Assert.Equal(AffiliateClickReportCommand.UnknownMarketplaceExitCode, unknownExitCode);
        Assert.Empty(unknownOutput);
        Assert.Contains("missing", error, StringComparison.Ordinal);

        await using var scope = factory.Services.CreateAsyncScope();
        var summary = scope.ServiceProvider.GetRequiredService<AffiliateClickSummary>();
        Assert.Equal(1, await summary.GetMonthlyClicksAsync("alpha", new DateOnly(2026, 12, 1), CancellationToken.None));
        Assert.Equal(4, await summary.GetMonthlyClicksAsync("alpha", new DateOnly(2027, 1, 20), CancellationToken.None));
        Assert.Equal(1, await summary.GetMonthlyClicksAsync("alpha", new DateOnly(2027, 2, 1), CancellationToken.None));
        Assert.Equal(0, await summary.GetMonthlyClicksAsync("missing", new DateOnly(2027, 1, 1), CancellationToken.None));
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(params string[] arguments)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var command = scope.ServiceProvider.GetServices<IHostCommand>().OfType<AffiliateClickReportCommand>().Single();
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = await command.RunAsync(arguments, output, error, CancellationToken.None);
        return (exitCode, output.ToString().ReplaceLineEndings("\n"), error.ToString());
    }
}
