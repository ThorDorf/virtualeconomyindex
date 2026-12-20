using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Seeding;

namespace VirtualEconomyIndex.Testing;

/// <summary>
/// The fixture of every integration test (architecture section 12): one MySQL container per test assembly, migrated and
/// loaded with the sample data set at <see cref="SampleNowUtc"/>. Tests that write call <see cref="ResetAsync"/> when their
/// class has finished.
/// </summary>
public sealed class DatabaseFixture : MySqlContainerFixture
{
    /// <summary>The moment the sample data is anchored at: 2027-01-01 12:00:00 Coordinated Universal Time.</summary>
    public static readonly DateTime SampleNowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Tables that hold migration seed rows and are kept by <see cref="ResetAsync"/>.</summary>
    private static readonly string[] KeptTableNames =
    [
        "games",
        "item_classes",
        "currencies",
        "release_cohorts",
        "operational_flags",
        "__EFMigrationsHistory",
    ];

    private IConfiguration? sampleConfiguration;

    public DatabaseFixture()
    {
        TimeProvider = new FakeTimeProvider(new DateTimeOffset(SampleNowUtc));
    }

    /// <summary>A fake clock that starts at <see cref="SampleNowUtc"/>. It cannot be set back (a fake clock only moves forward), so a test that needs another time
    /// creates its own <see cref="FakeTimeProvider"/> and registers it in <see cref="CreateServiceProvider"/>.</summary>
    public FakeTimeProvider TimeProvider { get; }

    /// <summary>The configuration of the sample data set (see <see cref="Testing.SampleConfiguration"/>); valid after the container started.</summary>
    public IConfiguration SampleConfiguration =>
        sampleConfiguration ??= Testing.SampleConfiguration.Create(ConnectionString);

    /// <summary>
    /// Builds a service provider with the context (counting its statements in <see cref="MySqlContainerFixture.StatementCounter"/>),
    /// <see cref="MySqlDataSource"/>, the fake <see cref="TimeProvider"/>, logging and <see cref="SampleConfiguration"/>, then
    /// calls <paramref name="configure"/>. Scopes are not validated, so a test may resolve a scoped query from the provider
    /// itself. The caller disposes the provider.
    /// </summary>
    public ServiceProvider CreateServiceProvider(Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton(SampleConfiguration);
        services.AddSingleton<TimeProvider>(TimeProvider);
        services.AddSingleton(_ => new MySqlDataSourceBuilder(ConnectionString).Build());
        services.AddDbContext<VirtualEconomyIndexDbContext>(options => options
            .UseMySQL(ConnectionString)
            .AddInterceptors(StatementCounter));
        configure(services);
        return services.BuildServiceProvider(validateScopes: false);
    }

    /// <summary>
    /// Empties every table except <c>games</c>, <c>item_classes</c>, <c>currencies</c>, <c>release_cohorts</c> and
    /// <c>operational_flags</c> (foreign key checks off), loads the sample data set again at <see cref="SampleNowUtc"/>.
    /// </summary>
    public async Task ResetAsync()
    {
        await TruncateAsync();
        await SeedAsync();
        StatementCounter.Reset();
    }

    protected override async Task AfterMigrationsAsync()
    {
        await SeedAsync();
    }

    private async Task SeedAsync()
    {
        await using var provider = CreateServiceProvider(services => services.AddSampleData());
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(SampleNowUtc, CancellationToken.None);
    }

    private async Task TruncateAsync()
    {
        await using var connection = CreateBulkConnection();
        await connection.OpenAsync();

        var tableNames = new List<string>();
        await using (var listCommand = new MySqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE'",
            connection))
        await using (var reader = await listCommand.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var tableName = reader.GetString(0);
                if (!KeptTableNames.Contains(tableName, StringComparer.OrdinalIgnoreCase))
                {
                    tableNames.Add(tableName);
                }
            }
        }

        await Execute(connection, "SET FOREIGN_KEY_CHECKS = 0");
        try
        {
            foreach (var tableName in tableNames)
            {
                await Execute(connection, $"TRUNCATE TABLE `{tableName.Replace("`", "``", StringComparison.Ordinal)}`");
            }
        }
        finally
        {
            await Execute(connection, "SET FOREIGN_KEY_CHECKS = 1");
        }
    }

    private static async Task Execute(MySqlConnection connection, string commandText)
    {
#pragma warning disable CA2100 // Table names come from information_schema, never from a caller.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
