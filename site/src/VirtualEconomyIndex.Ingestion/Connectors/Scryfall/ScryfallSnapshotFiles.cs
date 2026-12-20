namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>
/// The files of one bulk file in the connector folder (task EXP-042 step 3). A name without <c>.partial</c> is always a
/// complete file.
/// </summary>
internal sealed class ScryfallSnapshotFiles(string directory, string stamp)
{
    public const string CompressedPrefix = "default-cards-";
    public const string StagedPrefix = "staged-";
    public const string CompressedSuffix = ".jsonl.gz";
    public const string JsonLinesSuffix = ".jsonl";
    public const string PartialSuffix = ".partial";

    public string Directory { get; } = directory;

    public string Stamp { get; } = stamp;

    public string CompressedPartial => Compressed + PartialSuffix;

    public string Compressed => Path.Combine(Directory, CompressedPrefix + Stamp + CompressedSuffix);

    public string DecompressedPartial => Decompressed + PartialSuffix;

    public string Decompressed => Path.Combine(Directory, CompressedPrefix + Stamp + JsonLinesSuffix);

    public string StagedPartial => Staged + PartialSuffix;

    public string Staged => Path.Combine(Directory, StagedPrefix + Stamp + JsonLinesSuffix);

    /// <summary>The newest complete staged file of the folder, or null when there is none.</summary>
    public static string? FindNewestStaged(string directory) =>
        System.IO.Directory.EnumerateFiles(directory, StagedPrefix + "*")
            .Where(path => Path.GetFileName(path).EndsWith(JsonLinesSuffix, StringComparison.Ordinal))
            .OrderByDescending(path => Path.GetFileName(path), StringComparer.Ordinal)
            .FirstOrDefault();

    /// <summary>The length of a file, or -1 when it does not exist.</summary>
    public static long LengthOf(string path)
    {
        FileInfo file = new(path);
        return file.Exists ? file.Length : -1;
    }

    /// <summary>Sets a file to a length, creating it when it does not exist, and flushes it to disk.</summary>
    public static void SetLength(string path, long length)
    {
        using FileStream stream = new(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        if (stream.Length != length)
        {
            stream.SetLength(length);
            stream.Flush(flushToDisk: true);
        }
    }

    /// <summary>Deletes the files of this stamp from <paramref name="phase"/> on; the complete staged file is never deleted here.</summary>
    public void DeleteFrom(ScryfallPreparationPhase phase)
    {
        if (phase == ScryfallPreparationPhase.Downloading)
        {
            File.Delete(CompressedPartial);
            File.Delete(Compressed);
        }

        if (phase is ScryfallPreparationPhase.Downloading or ScryfallPreparationPhase.Decompressing)
        {
            File.Delete(DecompressedPartial);
            File.Delete(Decompressed);
        }

        File.Delete(StagedPartial);
    }

    /// <summary>
    /// The clean-up after a complete staged file (task EXP-042 step 4 (e)): keeps only this stamp's gzip file and staged
    /// file, and deletes every other file of the connector's naming in the folder.
    /// </summary>
    public void DeleteAllButCompressedAndStaged()
    {
        string keptCompressed = Path.GetFileName(Compressed);
        string keptStaged = Path.GetFileName(Staged);
        foreach (string path in System.IO.Directory.EnumerateFiles(Directory))
        {
            string name = Path.GetFileName(path);
            if (name == keptCompressed || name == keptStaged)
            {
                continue;
            }

            bool ours = name.EndsWith(PartialSuffix, StringComparison.Ordinal)
                || (name.StartsWith(CompressedPrefix, StringComparison.Ordinal)
                    && (name.EndsWith(CompressedSuffix, StringComparison.Ordinal) || name.EndsWith(JsonLinesSuffix, StringComparison.Ordinal)))
                || (name.StartsWith(StagedPrefix, StringComparison.Ordinal) && name.EndsWith(JsonLinesSuffix, StringComparison.Ordinal));
            if (ours)
            {
                File.Delete(path);
            }
        }
    }
}
