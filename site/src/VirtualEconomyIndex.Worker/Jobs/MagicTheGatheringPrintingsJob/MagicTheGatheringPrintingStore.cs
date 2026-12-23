using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;

/// <summary>
/// Keeps the printings in <c>printings.json</c> in the folder of the Scryfall connector. The file is made again from every new bulk
/// file, so losing it loses nothing.
/// </summary>
public sealed class MagicTheGatheringPrintingStore(IConnectorDataDirectory connectorDataDirectory) : IDisposable
{
    public const string FileName = "printings.json";

    private readonly SemaphoreSlim reading = new(1, 1);

    /// <summary>Replaced as a whole, so that no reader sees the time of one file with the prices of another.</summary>
    private volatile KnownFile? latest;

    public void Dispose() => reading.Dispose();

    /// <summary>The newest prices, or null while there are none. The file is read again only after it changed.</summary>
    public async Task<MagicTheGatheringPrintingPrices?> ReadAsync(CancellationToken cancellationToken)
    {
        var path = FilePath();
        if (!File.Exists(path))
        {
            return null;
        }

        var writtenAtUtc = File.GetLastWriteTimeUtc(path);
        if (latest is { } known && known.WrittenAtUtc == writtenAtUtc)
        {
            return known.Prices;
        }

        // One request reads the file; the others wait for it.
        await reading.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (latest is not { } read || read.WrittenAtUtc != writtenAtUtc)
            {
                // Shared for deletion, because Windows refuses to replace a file that is open otherwise.
                await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                read = new KnownFile(writtenAtUtc, await JsonSerializer.DeserializeAsync<MagicTheGatheringPrintingPrices>(file, cancellationToken: cancellationToken).ConfigureAwait(false));
                latest = read;
            }

            return read.Prices;
        }
        finally
        {
            reading.Release();
        }
    }

    public async Task WriteAsync(MagicTheGatheringPrintingPrices prices, CancellationToken cancellationToken)
    {
        var path = FilePath();
        var partialPath = path + ".partial";
        await File.WriteAllTextAsync(partialPath, JsonSerializer.Serialize(prices), cancellationToken).ConfigureAwait(false);

        // No page of this process is reading while the file is replaced.
        await reading.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            File.Move(partialPath, path, overwrite: true);
        }
        finally
        {
            reading.Release();
        }
    }

    private sealed record KnownFile(DateTime WrittenAtUtc, MagicTheGatheringPrintingPrices? Prices);

    private string FilePath() => Path.Combine(connectorDataDirectory.GetDirectory(ScryfallConnector.StaticConnectorName), FileName);
}
