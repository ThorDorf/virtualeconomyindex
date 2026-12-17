using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Data.Tests.Composition.Commands;

/// <summary>A host command with a configurable name and exit code that records the arguments it received.</summary>
public sealed class RecordingHostCommand(string name, int exitCode) : IHostCommand
{
    public string Name { get; } = name;

    public IReadOnlyList<string>? ReceivedArguments { get; private set; }

    public Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ReceivedArguments = arguments;
        return Task.FromResult(exitCode);
    }
}
