using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Composition.Hosting;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Tests.ProviderVerification;

namespace VirtualEconomyIndex.Data.Tests.Composition.Hosting;

/// <summary>
/// The logger provider writing to MySQL 8.4. The table is created by hand from the columns of architecture section 9.7,
/// because its migration belongs to workstream DAT.
/// </summary>
[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class ApplicationLogIntegrationTests(MySqlContainerFixture fixture)
{
    private const string CreateTableStatement = """
        CREATE TABLE application_log (
            identifier BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
            logged_at_utc DATETIME(6) NOT NULL,
            level VARCHAR(16) NOT NULL,
            category VARCHAR(200) NOT NULL,
            message TEXT NOT NULL,
            exception_text TEXT NULL,
            trace_identifier VARCHAR(100) NULL,
            job_name VARCHAR(100) NULL,
            connector_name VARCHAR(100) NULL,
            job_run_identifier BIGINT NULL,
            INDEX ix_application_log_logged_at_utc (logged_at_utc)
        ) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci
        """;

    [Fact]
    public async Task A_warning_with_a_job_name_scope_becomes_one_row()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await CreateTableAsync(connectionString);
        await using var services = BuildServices(connectionString);
        var statistics = services.GetRequiredService<ApplicationLogStatistics>();
        var provider = services.GetRequiredService<ApplicationLogLoggerProvider>();

        using (var loggerFactory = new LoggerFactory([provider]))
        {
            var logger = loggerFactory.CreateLogger("VirtualEconomyIndex.Worker.Jobs.ProbeJob");
            using (logger.BeginScope(new Dictionary<string, object?> { [ApplicationLogScopeNames.JobName] = "ReferencePriceJob" }))
            {
                logger.Write(LogLevel.Warning, "Probe warning");
            }
        }

        provider.Dispose();

        Assert.Equal(1, statistics.WrittenEntryCount);
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT level, category, message, job_name, job_run_identifier, connector_name, logged_at_utc FROM application_log";
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("Warning", reader.GetString(0));
        Assert.Equal("VirtualEconomyIndex.Worker.Jobs.ProbeJob", reader.GetString(1));
        Assert.Equal("Probe warning", reader.GetString(2));
        Assert.Equal("ReferencePriceJob", reader.GetString(3));
        Assert.True(reader.IsDBNull(4));
        Assert.True(reader.IsDBNull(5));
        Assert.Equal(ApplicationLogLoggerProviderFactory.Now.UtcDateTime, reader.GetDateTime(6));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task A_missing_table_is_a_counted_failure()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var services = BuildServices(connectionString);
        var statistics = services.GetRequiredService<ApplicationLogStatistics>();
        var provider = services.GetRequiredService<ApplicationLogLoggerProvider>();

        provider.CreateLogger("VirtualEconomyIndex.Worker.Jobs.ProbeJob").Write(LogLevel.Error, "No table yet");
        provider.Dispose();

        Assert.Equal(1, statistics.FailedWriteCount);
        Assert.Equal(0, statistics.WrittenEntryCount);
    }

    private static ServiceProvider BuildServices(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddDatabase(MigrationServices.CreateConfiguration(connectionString));
        services.AddSingleton(Options.Create(new ApplicationLogLoggerOptions()));
        services.AddSingleton<ApplicationLogStatistics>();
        services.AddSingleton<IApplicationLogWriter, MySqlApplicationLogWriter>();
        services.AddSingleton<TimeProvider>(new Microsoft.Extensions.Time.Testing.FakeTimeProvider(ApplicationLogLoggerProviderFactory.Now));
        services.AddSingleton<ApplicationLogLoggerProvider>();
        return services.BuildServiceProvider();
    }

    private static async Task CreateTableAsync(string connectionString)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = CreateTableStatement;
        await command.ExecuteNonQueryAsync();
    }
}
