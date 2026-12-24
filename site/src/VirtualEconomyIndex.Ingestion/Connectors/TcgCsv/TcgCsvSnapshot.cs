using System.Runtime.CompilerServices;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>
/// The files of the folder of one connector, registered under its name: the newest complete snapshot, one <see cref="TcgCsvCard"/> per line, and the one in
/// preparation with its list of sets. The catalogue import reads the same snapshot the prices come from.
/// </summary>
public sealed class TcgCsvSnapshot(string connectorName, IConnectorDataDirectory connectorDataDirectory)
{
    private const string SnapshotFileName = "cards.jsonl";

    internal string SnapshotPath => GetPath(SnapshotFileName);

    internal string PartialPath => GetPath(SnapshotFileName + ".partial");

    internal string SetsPath => GetPath("sets.json.partial");

    public bool Exists => File.Exists(SnapshotPath);

    /// <summary>When the newest complete snapshot was finished.</summary>
    public DateTime ReadAtUtc => File.GetLastWriteTimeUtc(SnapshotPath);

    public async IAsyncEnumerable<TcgCsvCard> ReadCardsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using StreamReader reader = new(SnapshotPath);
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (line.Length > 0 && JsonSerializer.Deserialize<TcgCsvCard>(line) is { } card)
            {
                yield return card;
            }
        }
    }

    private string GetPath(string fileName) => Path.Combine(connectorDataDirectory.GetDirectory(connectorName), fileName);
}
