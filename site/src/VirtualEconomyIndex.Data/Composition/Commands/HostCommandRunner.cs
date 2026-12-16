using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Data.Composition.Commands;

public static class HostCommandRunner
{
    public const string FlagPrefix = "--";

    /// <summary>
    /// Runs the registered <see cref="IHostCommand"/> named by <c>arguments[0]</c> (<c>--&lt;Name&gt;</c>, compared ordinally)
    /// with the remaining arguments and returns its exit code. Returns <see langword="null"/> when there is no argument,
    /// when the first argument does not start with <c>--</c> or when no command has that name; the host then runs as usual.
    /// Throws <see cref="InvalidOperationException"/> when two registered commands share a name.
    /// </summary>
    public static async Task<int?> TryRunAsync(IHost host, string[] arguments, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(arguments);

        if (arguments.Length == 0 || !arguments[0].StartsWith(FlagPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        await using var scope = host.Services.CreateAsyncScope();
        var commands = scope.ServiceProvider.GetServices<IHostCommand>().ToList();
        ThrowOnDuplicateNames(commands);

        var requestedName = arguments[0][FlagPrefix.Length..];
        var command = commands.FirstOrDefault(candidate => string.Equals(candidate.Name, requestedName, StringComparison.Ordinal));
        if (command is null)
        {
            return null;
        }

        return await command.ExecuteAsync(arguments[1..], cancellationToken).ConfigureAwait(false);
    }

    private static void ThrowOnDuplicateNames(List<IHostCommand> commands)
    {
        var duplicates = commands
            .GroupBy(command => command.Name, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => $"'{group.Key}' ({string.Join(", ", group.Select(command => command.GetType().FullName))})")
            .ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException(
                $"Two or more host commands share a name: {string.Join("; ", duplicates)}. Every {nameof(IHostCommand)}.{nameof(IHostCommand.Name)} must be unique.");
        }
    }
}
