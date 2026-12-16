using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.Context;

public sealed class DatabaseModuleTests
{
    private const string ConnectionString = "Server=localhost;Port=3307;Database=module_probe;User ID=module_probe;Password=module_probe";

    [Fact]
    public async Task A_missing_connection_string_fails_at_start_with_the_expected_message()
    {
        using var host = BuildHost(connectionString: null);

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains(DatabaseConnectionString.MissingMessage, exception.Failures);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_missing_connection_string_fails_when_the_data_source_or_the_context_is_resolved(string? connectionString)
    {
        using var host = BuildHost(connectionString);
        using var scope = host.Services.CreateScope();

        var dataSourceException = Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<MySqlDataSource>());
        var contextException = Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());

        Assert.Equal(DatabaseConnectionString.MissingMessage, dataSourceException.Message);
        Assert.Equal(DatabaseConnectionString.MissingMessage, contextException.Message);
    }

    [Fact]
    public void The_message_names_the_key_and_the_environment_variable()
    {
        Assert.Contains("ConnectionStrings:VirtualEconomyIndex", DatabaseConnectionString.MissingMessage, StringComparison.Ordinal);
        Assert.Contains("ConnectionStrings__VirtualEconomyIndex", DatabaseConnectionString.MissingMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task With_a_connection_string_the_host_starts_and_both_drivers_get_it()
    {
        using var host = BuildHost(ConnectionString);

        await host.StartAsync();
        try
        {
            using var scope = host.Services.CreateScope();
            var dataSource = scope.ServiceProvider.GetRequiredService<MySqlDataSource>();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

            Assert.Same(dataSource, host.Services.GetRequiredService<MySqlDataSource>());
            Assert.Equal("module_probe", new MySqlConnectionStringBuilder(dataSource.ConnectionString).Database);
            Assert.Equal("MySql.EntityFrameworkCore", context.Database.ProviderName);
            Assert.Equal(30, context.Database.GetCommandTimeout());
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Fact]
    public void The_command_timeout_comes_from_configuration()
    {
        using var host = BuildHost(ConnectionString, new Dictionary<string, string?> { ["Database:CommandTimeoutSeconds"] = "75" });
        using var scope = host.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        Assert.Equal(75, context.Database.GetCommandTimeout());
    }

    [Fact]
    public void An_invalid_command_timeout_fails_validation()
    {
        using var host = BuildHost(ConnectionString, new Dictionary<string, string?> { ["Database:CommandTimeoutSeconds"] = "0" });

        Assert.Throws<OptionsValidationException>(() => host.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value);
    }

    [Fact]
    public void The_fragment_ships_with_the_documented_defaults()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Data.Database.json");

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var database = document.RootElement.GetProperty("Database");

        Assert.Equal(30, database.GetProperty("CommandTimeoutSeconds").GetInt32());
        Assert.False(database.GetProperty("MigrateAtStart").GetBoolean());
    }

    [Fact]
    public void The_module_is_found_by_discovery()
    {
        var catalogue = ModuleCatalogue.Load([typeof(DatabaseModule).Assembly]);

        Assert.Contains(typeof(DatabaseModule), catalogue.ModuleTypes);
    }

    [Fact]
    public void The_design_time_factory_creates_the_context_without_a_database()
    {
        using var context = new DesignTimeDbContextFactory().CreateDbContext([]);

        Assert.Equal("MySql.EntityFrameworkCore", context.Database.ProviderName);
    }

    private static IHost BuildHost(string? connectionString, IDictionary<string, string?>? extraSettings = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        var settings = new Dictionary<string, string?> { [DatabaseConnectionString.ConfigurationKey] = connectionString };
        foreach (var setting in extraSettings ?? new Dictionary<string, string?>())
        {
            settings[setting.Key] = setting.Value;
        }

        builder.Configuration.AddInMemoryCollection(settings);
        new DatabaseModule().Register(builder.Services, builder.Configuration, builder.Environment);
        return builder.Build();
    }
}
