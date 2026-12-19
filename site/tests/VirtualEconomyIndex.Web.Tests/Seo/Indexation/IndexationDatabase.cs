using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Web.Seo.Indexation;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Indexation;

/// <summary>The Web host against MySQL 8.4 in a container with the sample data set (one <c>indexation_checks</c> row for cohort 1).</summary>
public sealed class IndexationDatabase : IAsyncLifetime, IDisposable
{
    private const string DatabaseName = "virtualeconomyindex";
    private const string RootPassword = "seo-indexation";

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

    /// <summary>Runs <c>--seo-indexation-import</c> with <paramref name="arguments"/> in a new scope of the host.</summary>
    public async Task<(int ExitCode, string Output)> RunAsync(params string[] arguments)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var command = scope.ServiceProvider.GetServices<IHostCommand>().OfType<IndexationImportHostCommand>().Single();
        using var output = new StringWriter();
        var exitCode = await command.RunAsync(arguments, output, CancellationToken.None);
        return (exitCode, output.ToString());
    }

    /// <summary>The sample row of cohort 1, read through the store.</summary>
    public async Task<IndexationCheckEntry> ReadSampleRowAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IIndexationCheckStore>();
        var cohort = await store.GetCohortAsync(1, CancellationToken.None);
        return (await store.GetNewestAsync(cohort!.Identifier, CancellationToken.None))!;
    }

    /// <summary>Every column of every row of <c>indexation_checks</c>, one string per row.</summary>
    public async Task<List<string>> ReadRowsAsync()
    {
        var rows = new List<string>();
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT * FROM indexation_checks ORDER BY identifier", connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);
            rows.Add(string.Join('|', values.Select(value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture))));
        }

        return rows;
    }
}
