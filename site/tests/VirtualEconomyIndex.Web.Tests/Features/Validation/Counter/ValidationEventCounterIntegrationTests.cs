using System.Net;
using MySqlConnector;
using Testcontainers.MySql;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

/// <summary>The counter against MySQL 8.4 in a container, with the migrations applied by the host.</summary>
[Trait("Category", "Integration")]
public sealed class ValidationEventCounterIntegrationTests : IAsyncLifetime
{
    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase("virtualeconomyindex")
        .WithUsername("root")
        .WithPassword("validation-counter")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    public Task InitializeAsync() => container.StartAsync();

    public async Task DisposeAsync() => await container.DisposeAsync();

    [Fact]
    public async Task Two_valid_posts_give_event_count_2_for_that_day_and_an_invalid_post_writes_nothing()
    {
        using var host = new ValidationTestHost(connectionString: container.GetConnectionString(), migrate: true);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        using var first = await ValidationTestHost.PostAsync(client, "val-e99", "control", "exposure");
        using var second = await ValidationTestHost.PostAsync(client, "val-e99", "control", "exposure");
        using var other = await ValidationTestHost.PostAsync(client, "val-e99", "variant", "exposure");
        using var invalid = await ValidationTestHost.PostAsync(client, "val-e99", "nonexistent", "exposure");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, other.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        await using var connection = new MySqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT arm_key, event_count, event_date FROM validation_event_counts ORDER BY arm_key";
        var rows = new List<(string Arm, long Count, DateTime Date)>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                rows.Add((reader.GetString(0), reader.GetInt64(1), reader.GetDateTime(2)));
            }
        }

        Assert.Equal([("control", 2L, new DateTime(2027, 3, 10)), ("variant", 1L, new DateTime(2027, 3, 10))], rows);
    }
}
