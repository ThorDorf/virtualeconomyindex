namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>
/// The response body seen by the rest of the pipeline while <see cref="EntityTagMiddleware"/> runs. At the first write it
/// decides, from the status code, the content type and the content length, whether the response may be tagged; a
/// response that may be tagged is kept in memory until it grows beyond the limit, after which it, like every other
/// response, is written straight to the original body.
/// </summary>
internal sealed class EntityTagBufferingStream : Stream
{
    private readonly Stream inner;
    private readonly HttpResponse response;
    private readonly long maximumBodySizeBytes;
    private MemoryStream? buffer;
    private bool isDecided;
    private bool isPassingThrough;

    public EntityTagBufferingStream(Stream inner, HttpResponse response, long maximumBodySizeBytes)
    {
        this.inner = inner;
        this.response = response;
        this.maximumBodySizeBytes = maximumBodySizeBytes;
    }

    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => true;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>True once the body went straight to the original body; nothing is left to write.</summary>
    public bool IsPassingThrough => isPassingThrough;

    /// <summary>Everything written so far while the body is kept in memory.</summary>
    public ReadOnlyMemory<byte> BufferedBody =>
        buffer is null ? ReadOnlyMemory<byte>.Empty : buffer.GetBuffer().AsMemory(0, (int)buffer.Length);

    /// <summary>Status 200 with content type <c>text/html</c>.</summary>
    public static bool IsTaggable(HttpResponse response)
    {
        return response.StatusCode == StatusCodes.Status200OK
            && response.ContentType is { } contentType
            && contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase);
    }

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        if (!isDecided)
        {
            Decide();
        }

        if (!isPassingThrough && this.buffer!.Length + buffer.Length <= maximumBodySizeBytes)
        {
            this.buffer.Write(buffer);
            return;
        }

        if (!isPassingThrough)
        {
            SwitchToPassThrough();
            this.buffer!.WriteTo(inner);
            this.buffer = null;
        }

        inner.Write(buffer);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (!isDecided)
        {
            Decide();
        }

        if (!isPassingThrough && this.buffer!.Length + buffer.Length <= maximumBodySizeBytes)
        {
            this.buffer.Write(buffer.Span);
            return;
        }

        if (!isPassingThrough)
        {
            SwitchToPassThrough();
            var buffered = this.buffer!;
            this.buffer = null;
            await inner.WriteAsync(buffered.GetBuffer().AsMemory(0, (int)buffered.Length), cancellationToken).ConfigureAwait(false);
        }

        await inner.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
    }

    public override void Flush()
    {
        if (isPassingThrough)
        {
            inner.Flush();
        }
    }

    public override Task FlushAsync(CancellationToken cancellationToken) =>
        isPassingThrough ? inner.FlushAsync(cancellationToken) : Task.CompletedTask;

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            buffer?.Dispose();
            buffer = null;
        }

        base.Dispose(disposing);
    }

    private void Decide()
    {
        isDecided = true;
        if (IsTaggable(response) && (response.ContentLength is null || response.ContentLength <= maximumBodySizeBytes))
        {
            buffer = new MemoryStream();
        }
        else
        {
            isPassingThrough = true;
        }
    }

    private void SwitchToPassThrough()
    {
        isPassingThrough = true;
    }
}
