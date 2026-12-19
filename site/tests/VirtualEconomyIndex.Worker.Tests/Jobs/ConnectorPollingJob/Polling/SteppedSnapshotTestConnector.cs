using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// A test connector that prepares its snapshot in steps the way decision DATA-9 describes, without the network: each
/// preparation copies at most <c>linesPerStep</c> lines of a local source file into a staged file in its own folder of
/// <see cref="IConnectorDataDirectory"/>, with the line position as its cursor. The staged file is complete when every line
/// is copied; <see cref="FetchAsync"/> then emits it. A repeated call with the same cursor first cuts the partial staged file
/// to that position, so it leaves the same file.
/// </summary>
public sealed class SteppedSnapshotTestConnector(
    string connectorName,
    string sourcePath,
    IConnectorDataDirectory dataDirectory,
    int linesPerStep) : ISnapshotPreparingConnector
{
    private const string PartialFileName = "staged.jsonl.partial";
    private const string StagedFileName = "staged.jsonl";

    public string ConnectorName { get; } = connectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public int PreparationCallCount { get; private set; }

    public int FetchCallCount { get; private set; }

    public async Task<SnapshotPreparation> PrepareSnapshotAsync(ConnectorFetchContext context, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        PreparationCallCount++;

        var sourceLines = await File.ReadAllLinesAsync(sourcePath, cancellationToken);
        var directory = dataDirectory.GetDirectory(ConnectorName);
        var stagedPath = Path.Combine(directory, StagedFileName);
        var partialPath = Path.Combine(directory, PartialFileName);
        var position = context.ResumeCursor is null ? 0 : int.Parse(context.ResumeCursor, CultureInfo.InvariantCulture);

        // The source is unchanged since the last staged snapshot.
        if (position == sourceLines.Length && File.Exists(stagedPath))
        {
            return Ready(position, sourceLines.Length);
        }

        // A cursor past the end without a staged file starts again.
        if (position >= sourceLines.Length)
        {
            position = 0;
        }

        var partialLines = File.Exists(partialPath) ? await File.ReadAllLinesAsync(partialPath, cancellationToken) : [];
        var next = Math.Min(sourceLines.Length, position + linesPerStep);
        var lines = partialLines.Take(position).Concat(sourceLines.Skip(position).Take(next - position));
        await File.WriteAllLinesAsync(partialPath, lines, cancellationToken);

        if (next < sourceLines.Length)
        {
            return new SnapshotPreparation(
                SnapshotPreparationStatus.InProgress,
                next.ToString(CultureInfo.InvariantCulture),
                next,
                sourceLines.Length,
                string.Create(CultureInfo.InvariantCulture, $"staged {next} of {sourceLines.Length} lines"));
        }

        File.Move(partialPath, stagedPath, overwrite: true);
        return Ready(next, sourceLines.Length);
    }

    public IAsyncEnumerable<MarketplaceObservation> FetchAsync(ConnectorFetchContext context, CancellationToken cancellationToken)
    {
        FetchCallCount++;
        return EnumerateAsync(Path.Combine(dataDirectory.GetDirectory(ConnectorName), StagedFileName), cancellationToken);
    }

    private static SnapshotPreparation Ready(int position, int total) =>
        new(
            SnapshotPreparationStatus.Ready,
            position.ToString(CultureInfo.InvariantCulture),
            position,
            total,
            string.Create(CultureInfo.InvariantCulture, $"staged {total} lines"));

    private static async IAsyncEnumerable<MarketplaceObservation> EnumerateAsync(string stagedPath, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var line in await File.ReadAllLinesAsync(stagedPath, cancellationToken))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                yield return JsonSerializer.Deserialize<MarketplaceObservation>(line)
                    ?? throw new InvalidDataException("A staged line holds no observation.");
            }
        }
    }
}
