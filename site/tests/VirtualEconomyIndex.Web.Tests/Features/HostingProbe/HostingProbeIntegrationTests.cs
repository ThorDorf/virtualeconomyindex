using System.Net;
using MySqlConnector;
using VirtualEconomyIndex.Web.Features.HostingProbe;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Features.HostingProbe;

/// <summary>The database lines of the hosting probe against MySQL 8.4 in a container (decision TECH-8).</summary>
[Trait("Category", "Integration")]
public sealed class HostingProbeIntegrationTests : IAsyncLifetime
{
    private string databaseConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("hosting_probe");
    }

    public async Task DisposeAsync()
    {
        await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);
    }

    [Fact]
    public async Task The_database_lines_report_the_server_the_size_the_round_trips_and_the_bulk_insert()
    {
        var connectionString = databaseConnectionString;
        using var host = new HostingProbeTestHost(connectionString);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"{HostingProbeEndpoint.Path}?key={HostingProbeTestHost.OwnerKey}", UriKind.Relative));
        var lines = (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.MySqlServer}: version 8.4.", StringComparison.Ordinal) && line.Contains("max_connections ", StringComparison.Ordinal) && line.Contains("time_zone ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.DatabaseSize}: ", StringComparison.Ordinal) && line.EndsWith($"(database {new MySqlConnectionStringBuilder(databaseConnectionString).Database})", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.RoundTripMedian}: ", StringComparison.Ordinal) && line.Contains("(20 round trips", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith($"{HostingProbeLabels.BulkInsert}: succeeded, 1000 rows into a temporary table in ", StringComparison.Ordinal) && line.EndsWith("(1000 rows affected)", StringComparison.Ordinal));
    }
}
