namespace VirtualEconomyIndex.Data.Composition.Commands;

/// <summary>
/// A one-off command of the Web host, run as <c>dotnet run --project site/src/VirtualEconomyIndex.Web -- --&lt;Name&gt; &lt;arguments&gt;</c>
/// (architecture section 9.1). Register implementations as scoped <see cref="IHostCommand"/> services in the feature's
/// module. <see cref="HostCommandRunner"/> runs the command instead of the web application and the process exits with
/// the returned code.
/// </summary>
public interface IHostCommand
{
    /// <summary>The flag without its leading <c>--</c>, for example <c>migrate</c>. Unique across the application.</summary>
    string Name { get; }

    /// <summary>Runs the command with the arguments that follow its flag and returns the process exit code (0 is success).</summary>
    Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
