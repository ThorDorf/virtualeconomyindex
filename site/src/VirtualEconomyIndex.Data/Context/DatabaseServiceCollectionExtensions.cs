using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Data.Context;

public static class DatabaseServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="DatabaseOptions"/> (validated at start), <see cref="VirtualEconomyIndexDbContext"/> on Oracle's
    /// <c>MySql.EntityFrameworkCore</c> provider and a singleton <see cref="MySqlDataSource"/> for raw SQL and bulk
    /// writes (architecture section 2.4). Both read <c>ConnectionStrings:VirtualEconomyIndex</c>; when it is missing the
    /// host fails at start with <see cref="DatabaseConnectionString.MissingMessage"/>, and so does resolving either service.
    /// </summary>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(_ => DatabaseConnectionString.IsPresent(configuration), DatabaseConnectionString.MissingMessage)
            .ValidateOnStart();

        services.TryAddSingleton(_ => new MySqlDataSourceBuilder(DatabaseConnectionString.Read(configuration)).Build());

        services.TryAddSingleton(serviceProvider => new KeepConnectionOpenInterceptor(
            TimeSpan.FromSeconds(serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MaximumIdleSeconds),
            serviceProvider.GetService<TimeProvider>() ?? TimeProvider.System));

        services.TryAddSingleton(serviceProvider => new QueryTimeLimitInterceptor(
            serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.CommandTimeoutSeconds));

        services.TryAddSingleton<DatabaseTimesInterceptor>();

        services.AddDbContext<VirtualEconomyIndexDbContext>((serviceProvider, options) =>
        {
            var connectionString = DatabaseConnectionString.Read(configuration);
            var databaseOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            options.UseMySQL(
                connectionString,
                mySqlOptions => mySqlOptions.CommandTimeout(databaseOptions.CommandTimeoutSeconds));
            options.AddInterceptors(
                serviceProvider.GetRequiredService<KeepConnectionOpenInterceptor>(),
                serviceProvider.GetRequiredService<QueryTimeLimitInterceptor>(),
                serviceProvider.GetRequiredService<DatabaseTimesInterceptor>());
        });

        return services;
    }
}
