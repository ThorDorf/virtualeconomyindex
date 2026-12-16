using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Composition.Migration;

namespace VirtualEconomyIndex.Data.Composition.Commands;

/// <summary><c>--migrate</c>: applies pending migrations and the post-migration steps, then exits (architecture section 9.1).</summary>
public sealed partial class MigrateHostCommand(IServiceProvider services, ILogger<MigrateHostCommand> logger) : IHostCommand
{
    public const string CommandName = "migrate";

    public string Name => CommandName;

    public async Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        try
        {
            var appliedCount = await DatabaseMigrator.RunAsync(services, cancellationToken).ConfigureAwait(false);
            await Console.Out.WriteLineAsync($"Applied {appliedCount} migrations.").ConfigureAwait(false);
            return 0;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogMigrationFailed(logger, exception);
            await Console.Error.WriteLineAsync($"Migration failed: {exception.Message}").ConfigureAwait(false);
            return 1;
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Critical, Message = "The migrate command failed.")]
    private static partial void LogMigrationFailed(ILogger logger, Exception exception);
}
