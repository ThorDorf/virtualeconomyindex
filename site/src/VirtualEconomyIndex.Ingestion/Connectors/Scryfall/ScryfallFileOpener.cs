namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>Opens the connector's files for sequential reading.</summary>
public interface IScryfallFileOpener
{
    /// <summary>Opens <paramref name="path"/> for reading from <paramref name="startPosition"/>; the caller only reads forward.</summary>
    Stream OpenRead(string path, long startPosition);
}

/// <summary>Opens a <see cref="FileStream"/> for sequential reading at a position.</summary>
public sealed class ScryfallFileOpener : IScryfallFileOpener
{
    private const int BufferBytes = 64 * 1024;

    public Stream OpenRead(string path, long startPosition)
    {
        FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferBytes, FileOptions.Asynchronous | FileOptions.SequentialScan);
        try
        {
            stream.Seek(startPosition, SeekOrigin.Begin);
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
