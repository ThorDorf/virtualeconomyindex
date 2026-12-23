using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;

/// <summary>Keeps the weekly prices of a game in one file in the folder of its connector, which a publish never touches.</summary>
public sealed class CollectedPricesStore(IConnectorDataDirectory directory)
{
    private const string FileName = "price-history.json";

    /// <summary>When the file was last written; null while there is none.</summary>
    public DateTime? WrittenAtUtc(string connectorName)
    {
        var path = PathOf(connectorName);
        return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : null;
    }

    public async Task<CollectedGame> ReadAsync(string connectorName, CancellationToken cancellationToken)
    {
        var path = PathOf(connectorName);
        if (!File.Exists(path))
        {
            return CollectedGame.Empty;
        }

        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<CollectedGame>(file, cancellationToken: cancellationToken) ?? CollectedGame.Empty;
    }

    public async Task WriteAsync(string connectorName, CollectedGame game, CancellationToken cancellationToken)
    {
        // Written beside its place and then moved, so nobody reads half a file.
        var path = PathOf(connectorName);
        var temporaryPath = path + "." + Path.GetRandomFileName();
        await File.WriteAllBytesAsync(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(game), cancellationToken);
        File.Move(temporaryPath, path, overwrite: true);
    }

    private string PathOf(string connectorName) => Path.Combine(directory.GetDirectory(connectorName), FileName);
}
