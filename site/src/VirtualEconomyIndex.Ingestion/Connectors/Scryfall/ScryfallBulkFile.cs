namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>Finds the bulk file that <see cref="ScryfallConnector"/> prepared, for readers that need more of a card than its price.</summary>
public static class ScryfallBulkFile
{
    /// <summary>
    /// The newest <c>default-cards-&lt;stamp&gt;.jsonl.gz</c> of the connector folder whose staged file exists too, or null. The
    /// staged file is written last, so a file found here was downloaded and decompressed completely.
    /// </summary>
    public static string? FindPrepared(string directory)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);

        if (ScryfallSnapshotFiles.FindNewestStaged(directory) is not { } staged)
        {
            return null;
        }

        string stamp = Path.GetFileName(staged)[ScryfallSnapshotFiles.StagedPrefix.Length..^ScryfallSnapshotFiles.JsonLinesSuffix.Length];
        string compressed = new ScryfallSnapshotFiles(directory, stamp).Compressed;
        return File.Exists(compressed) ? compressed : null;
    }
}
