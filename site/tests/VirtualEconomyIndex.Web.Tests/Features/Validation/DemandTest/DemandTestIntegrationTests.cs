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
        .WithPassword("demand-test")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    public Task InitializeAsync() => container.StartAsync();

    public async Task DisposeAsync() => await container.DisposeAsync();

    [Fact]
    public async Task A_second_sign_up_with_the_same_address_adds_no_row_and_no_count()
    {
        using var host = new DemandTestHost(connectionString: container.GetConnectionString(), migrate: true);
        using var client = host.Factory.CreateClient();

        using var first = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("Reader@Example.com", "control", "email-alert"));
        using var second = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields(" reader@example.com", "variant"));
        using var other = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("other@example.com", "control"));

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, other.StatusCode);
        Assert.Equal(2L, await ScalarAsync("SELECT COUNT(*) FROM validation_sign_ups"));
        Assert.Equal(2L, await ScalarAsync("SELECT CAST(COALESCE(SUM(event_count), 0) AS SIGNED) FROM validation_event_counts WHERE event_name = 'sign-up'"));
        Assert.Equal("email-alert", (await ScalarAsync("SELECT choice_keys FROM validation_sign_ups WHERE normalized_email = 'reader@example.com'")).ToString());
        Assert.Equal(2L, await ScalarAsync("SELECT COUNT(*) FROM validation_sign_ups WHERE delete_after_utc = '2028-03-10 12:00:00' AND page_type = 'slot-a'"));
    }

    [Fact]
    public async Task The_retention_rule_deletes_only_expired_rows_in_batches()
    {
        using var host = new DemandTestHost(connectionString: container.GetConnectionString(), migrate: true);
        using var client = host.Factory.CreateClient();
        using var warmUp = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("keep@example.com"));
        await using (var connection = new MySqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            for (var number = 0; number < 5; number++)
            {
                await using var command = connection.CreateCommand();
                command.CommandText =
                    "INSERT INTO validation_sign_ups (experiment_key, arm_key, normalized_email, page_type, created_at_utc, delete_after_utc) " +
                    "VALUES ('val-e99', 'control', @normalizedEmail, 'slot-a', '2026-01-01 00:00:00', '2027-01-01 00:00:00')";
                command.Parameters.AddWithValue("@normalizedEmail", $"old{number}@example.com");
                await command.ExecuteNonQueryAsync();
            }
        }

        await using var dataSource = new MySqlDataSource(container.GetConnectionString());
        var rule = new ValidationSignUpRetentionRule(dataSource);
        var now = new DateTime(2027, 3, 10, 12, 0, 0, DateTimeKind.Utc);

        var first = await rule.DeleteBatchAsync(now, 3, CancellationToken.None);
        var second = await rule.DeleteBatchAsync(now, 3, CancellationToken.None);
        var third = await rule.DeleteBatchAsync(now, 3, CancellationToken.None);

        Assert.Equal("validation_sign_ups", rule.TableName);
        Assert.Equal([3, 2, 0], [first, second, third]);
        Assert.Equal(1L, await ScalarAsync("SELECT COUNT(*) FROM validation_sign_ups"));
        Assert.Equal("keep@example.com", (await ScalarAsync("SELECT normalized_email FROM validation_sign_ups")).ToString());
    }

    private async Task<object> ScalarAsync(string sql)
    {
        await using var connection = new MySqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Only constant statements of this test class are passed in.
        command.CommandText = sql;
#pragma warning restore CA2100
        return (await command.ExecuteScalarAsync())!;
    }
}
