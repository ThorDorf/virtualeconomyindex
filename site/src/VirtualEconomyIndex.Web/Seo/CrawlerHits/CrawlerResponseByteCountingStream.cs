namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Passes every write on to the response body unchanged and counts the bytes. It wraps <c>HttpResponse.Body</c> for one
/// crawler request only.
/// </summary>
public sealed class CrawlerResponseByteCountingStream(Stream inner) : Stream
{
    private long writtenBytes;

    /// <summary>The bytes written through this stream.</summary>
    public long WrittenBytes => Interlocked.Read(ref writtenBytes);

    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => inner.CanWrite;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush() => inner.Flush();

    public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count)
    {
        inner.Write(buffer, offset, count);
        Interlocked.Add(ref writtenBytes, count);
    }

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        inner.Write(buffer);
        Interlocked.Add(ref writtenBytes, buffer.Length);
    }

    public override void WriteByte(byte value)
    {
        inner.WriteByte(value);
        Interlocked.Increment(ref writtenBytes);
    }

    public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        await inner.WriteAsync(buffer.AsMemory(offset, count), cancellationToken);
        Interlocked.Add(ref writtenBytes, count);
    }

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await inner.WriteAsync(buffer, cancellationToken);
        Interlocked.Add(ref writtenBytes, buffer.Length);
    }
}
