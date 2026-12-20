using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Scryfall;

/// <summary>
/// Opens files through <see cref="ForwardOnlyStream"/>, which forbids <c>Length</c>, <c>Position</c> and seeking, so a
/// test fails when the connector reads a file in any other way than forward from where it asked to start.
/// </summary>
internal sealed class ForwardOnlyFileOpener : IScryfallFileOpener
{
    private readonly ScryfallFileOpener inner = new();
    private readonly List<string> openedFileNames = [];
    private readonly Lock gate = new();

    public IReadOnlyList<string> OpenedFileNames
    {
        get
        {
            lock (gate)
            {
                return [.. openedFileNames];
            }
        }
    }

    public Stream OpenRead(string path, long startPosition)
    {
        lock (gate)
        {
            openedFileNames.Add(Path.GetFileName(path));
        }

        return new ForwardOnlyStream(inner.OpenRead(path, startPosition));
    }
}

/// <summary>A read-only stream that can only be read forward.</summary>
internal sealed class ForwardOnlyStream(Stream inner) : Stream
{
    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException("The connector must not ask for the length of a file it reads.");

    public override long Position
    {
        get => throw new NotSupportedException("The connector must not ask for the position of a file it reads.");
        set => throw new NotSupportedException("The connector must not seek in a file it reads.");
    }

    public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

    public override int Read(Span<byte> buffer) => inner.Read(buffer);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => inner.ReadAsync(buffer, cancellationToken);

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        inner.ReadAsync(buffer, offset, count, cancellationToken);

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("The connector must not seek in a file it reads.");

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override void Flush()
    {
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }

        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await inner.DisposeAsync();
        await base.DisposeAsync();
    }
}
