using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>What is stored next to the raw files so the copy can be checked before it is used.</summary>
internal sealed record LastGoodCopyManifest(
    string ContentHash,
    DateTime RetrievedAtUtc,
    IReadOnlyDictionary<string, int> RecordCounts);

/// <summary>The folder that holds the raw files of the last valid download and a manifest of their content hash.</summary>
internal sealed class ByMykelCatalogueLastGoodCopy(string directory)
{
    private const string ManifestFileName = "manifest.json";

    private static readonly JsonSerializerOptions ManifestSerializerOptions = new() { WriteIndented = true };

    /// <summary>The manifest, or null when the folder holds no readable manifest.</summary>
    public LastGoodCopyManifest? ReadManifest()
    {
        string path = Path.Combine(directory, ManifestFileName);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<LastGoodCopyManifest>(File.ReadAllBytes(path));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The raw files of the copy, or null when there is no copy, a file is missing or the files do not match the
    /// content hash of the manifest (a half-written or damaged copy is never used).
    /// </summary>
    public (LastGoodCopyManifest Manifest, Dictionary<string, byte[]> Files)? ReadFiles()
    {
        LastGoodCopyManifest? manifest = ReadManifest();
        if (manifest is null)
        {
            return null;
        }

        Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
        foreach (string fileName in ByMykelCatalogueFiles.All)
        {
            string path = Path.Combine(directory, fileName);
            if (!File.Exists(path))
            {
                return null;
            }

            files[fileName] = File.ReadAllBytes(path);
        }

        return ByMykelCatalogueParser.ComputeContentHash(files) == manifest.ContentHash ? (manifest, files) : null;
    }

    /// <summary>Writes every file and then the manifest, each through a temporary file that is moved into place.</summary>
    public void Write(IReadOnlyDictionary<string, byte[]> files, LastGoodCopyManifest manifest)
    {
        Directory.CreateDirectory(directory);
        foreach ((string fileName, byte[] bytes) in files)
        {
            WriteAtomically(fileName, bytes);
        }

        WriteAtomically(ManifestFileName, JsonSerializer.SerializeToUtf8Bytes(manifest, ManifestSerializerOptions));
    }

    private void WriteAtomically(string fileName, byte[] bytes)
    {
        string temporaryPath = Path.Combine(directory, $"{fileName}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(temporaryPath, bytes);
            File.Move(temporaryPath, Path.Combine(directory, fileName), overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
