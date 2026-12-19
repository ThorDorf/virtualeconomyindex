using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Web.Seo.Cohorts;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Cohorts;

/// <summary>
/// The Web host against MySQL 8.4 in a container with the sample data set (cohort 1 <c>Open</c> with 20 pages). One
/// instance per test class, because the write tests change cohort and page rows.
/// </summary>
public sealed class CohortsDatabase : IAsyncLifetime, IDisposable
{
    private const string DatabaseName = "virtualeconomyindex";
    private const string RootPassword = "seo-cohorts";

    private static readonly DateTime SampleNowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase(DatabaseName)
        .WithUsername("root")
        .WithPassword(RootPassword)
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    private string connectionString = string.Empty;

    public HostingWebApplicationFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        connectionString = $"Server={container.Hostname};Port={container.GetMappedPublicPort(MySqlBuilder.MySqlPort)};Database={DatabaseName};User ID=root;Password={RootPassword}";
        Factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?> { ["Database:MigrateAtStart"] = "true" });

        using var warmUp = Factory.CreateClient();
        await using var scope = Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(SampleNowUtc, CancellationToken.None);
    }

    public async Task DisposeAsync() => await container.DisposeAsync();

    public void Dispose() => Factory?.Dispose();

    /// <summary>Runs <c>--seo-cohorts</c> with <paramref name="arguments"/> in a new scope of the host, as the host command runner would.</summary>
    public async Task<(int ExitCode, string[] Lines)> RunAsync(params string[] arguments)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var command = scope.ServiceProvider.GetServices<IHostCommand>().OfType<CohortsHostCommand>().Single();
        using var output = new StringWriter();
        var exitCode = await command.RunAsync(arguments, output, CancellationToken.None);
        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToArray();
        return (exitCode, lines);
    }

    /// <summary>Every column of every row of <c>release_cohorts</c> and <c>page_index_states</c>, one string per row, in key order.</summary>
    public async Task<List<string>> ReadRowsAsync()
    {
        var rows = new List<string>();
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var commandText in new[] { "SELECT * FROM release_cohorts ORDER BY identifier", "SELECT * FROM page_index_states ORDER BY identifier" })
        {
#pragma warning disable CA2100 // Constant statements.
            await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var values = new object[reader.FieldCount];
                reader.GetValues(values);
                rows.Add(string.Join('|', values.Select(value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture))));
            }
        }

        return rows;
    }
}
