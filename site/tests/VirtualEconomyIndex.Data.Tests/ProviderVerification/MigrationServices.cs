using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition.Migration;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Service providers for the migrator tests, built with the production registration (<see cref="DatabaseServiceCollectionExtensions.AddDatabase"/>).</summary>
public static class MigrationServices
{
    public static IConfiguration CreateConfiguration(string connectionString, bool migrateAtStart = false)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [DatabaseConnectionString.ConfigurationKey] = connectionString,
                ["Database:MigrateAtStart"] = migrateAtStart ? "true" : "false",
            })
            .Build();
    }

    /// <summary>The production registration: the Data assembly holds the migrations (none yet).</summary>
    public static ServiceProvider Build(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDatabase(CreateConfiguration(connectionString));
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// The production registration, but the migrations are read from this test assembly (the two probe migrations),
    /// and the three order probe steps are registered.
    /// </summary>
    public static ServiceProvider BuildWithProbeMigrations(string connectionString, PostMigrationStepRecorder recorder)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDatabase(CreateConfiguration(connectionString));
        services.ConfigureDbContext<VirtualEconomyIndexDbContext>(options =>
            options.UseMySQL(connectionString, mySqlOptions => mySqlOptions.MigrationsAssembly(typeof(MigrationServices).Assembly.GetName().Name)));
        services.AddSingleton(recorder);
        services.AddScoped<IPostMigrationStep, OrderProbeStepBeta>();
        services.AddScoped<IPostMigrationStep, OrderProbeStepGamma>();
        services.AddScoped<IPostMigrationStep, OrderProbeStepAlpha>();
        return services.BuildServiceProvider();
    }
}
