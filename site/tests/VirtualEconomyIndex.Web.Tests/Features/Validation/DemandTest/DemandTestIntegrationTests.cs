using System.Net;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Web.Features.Validation.DemandTest;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

/// <summary>The sign-up endpoint and the retention rule against MySQL 8.4 in a container, with the migrations applied by the host.</summary>
[Trait("Category", "Integration")]
public sealed class DemandTestIntegrationTests : IAsyncLifetime
{
    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase("virtualeconomyindex")
        .WithUsername("root")
        .WithPassword("validation-demand-test")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    public Task InitializeAsync() => container.StartAsync();

    public async Task DisposeAsync() => await container.DisposeAsync();

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new MySqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Only the constant queries of this class are passed.
        command.CommandText = sql;
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public async Task A_second_sign_up_with_the_same_address_adds_no_row_and_no_count()
    {
        using var host = new DemandTestHost(connectionString: container.GetConnectionString(), migrate: true);
        using var client = host.Factory.CreateClient();

        using var first = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("visitor@example.com"));
        using var second = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("Visitor@Example.com"));

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM validation_sign_ups"));
        Assert.Equal(1, await ScalarAsync("SELECT COALESCE(SUM(event_count), 0) FROM validation_event_counts WHERE event_name = 'sign-up'"));
    }

    [Fact]
    public async Task The_retention_rule_deletes_only_expired_rows_in_batches()
    {
        using var host = new DemandTestHost(connectionString: container.GetConnectionString(), migrate: true);
        using (var client = host.Factory.CreateClient())
        {
            // Starting the host applies the migrations.
            using var warmUp = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("kept@example.com"));
        }

        await using (var connection = new MySqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO validation_sign_ups (experiment_key, arm_key, normalized_email, page_type, created_at_utc, delete_after_utc) VALUES " +
                "('val-e98', 'control', 'old-1@example.com', 'item-page-sidebar', '2026-01-01', '2027-01-01')," +
                "('val-e98', 'control', 'old-2@example.com', 'item-page-sidebar', '2026-01-01', '2027-01-02')," +
                "('val-e98', 'control', 'old-3@example.com', 'item-page-sidebar', '2026-01-01', '2027-01-03')";
            await command.ExecuteNonQueryAsync();
        }

        var rule = new ValidationSignUpRetentionRule(new MySqlDataSource(container.GetConnectionString()));
        var now = new DateTime(2027, 3, 10, 0, 0, 0, DateTimeKind.Utc);

        Assert.Equal(2, await rule.DeleteBatchAsync(now, 2, CancellationToken.None));
        Assert.Equal(1, await rule.DeleteBatchAsync(now, 2, CancellationToken.None));
        Assert.Equal(0, await rule.DeleteBatchAsync(now, 2, CancellationToken.None));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM validation_sign_ups"));
        Assert.Equal("validation_sign_ups", rule.TableName);
    }
}
