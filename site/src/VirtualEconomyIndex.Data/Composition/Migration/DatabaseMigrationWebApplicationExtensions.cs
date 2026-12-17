using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Composition.Migration;

public static partial class DatabaseMigrationWebApplicationExtensions
{
    /// <summary>
    /// Runs <see cref="DatabaseMigrator.RunAsync"/> when <c>Database:MigrateAtStart</c> is true (HOST-5: migrations run at
    /// application start). A failure is logged as <see cref="LogLevel.Critical"/> and rethrown, so the process exits.
    /// </summary>
    public static async Task MigrateDatabaseAtStartAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var options = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.MigrateAtStart)
        {
            return;
        }

        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseMigrator).FullName!);
        try
        {
            await DatabaseMigrator.RunAsync(app.Services, app.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            LogMigrationAtStartFailed(logger, exception);
            throw;
        }
    }

    [LoggerMessage(EventId = 3, Level = LogLevel.Critical, Message = "Applying database migrations at start failed; the application stops.")]
    private static partial void LogMigrationAtStartFailed(ILogger logger, Exception exception);
}
