using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Seeding;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

/// <summary>Builds a service provider with the sample data registrations against one database.</summary>
internal static class SampleDataTestHost
{
    /// <summary>The anchor time of the sample data in tests (read-model conventions).</summary>
    public static readonly DateTime SampleTimeUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static ServiceProvider Create(string connectionString, string environmentName = "Development")
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment(environmentName));
        services.AddSingleton(new MySqlDataSourceBuilder(connectionString).Build());
        services.AddDbContext<VirtualEconomyIndexDbContext>(options => options.UseMySQL(connectionString));
        services.AddSampleData();
        return services.BuildServiceProvider(validateScopes: true);
    }
}
