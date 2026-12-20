using System.Buffers;
using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>
/// Scryfall daily bulk file <c>default_cards</c> (data sources section 4.1; task EXP-042): the United States dollar price of
/// every usable printing, as one complete snapshot prepared over several <c>/jobs/run</c> steps (decision DATA-9,
/// architecture section 5.1). <see cref="PrepareSnapshotAsync"/> reads the listing, downloads the gzip-compressed JSON Lines
/// file in <c>Range</c> blocks, decompresses it and reads it into a compact staged file, all in the connector's own folder;
/// <see cref="FetchAsync"/> emits the staged file without any request. The kill switch is <c>Connectors:Scryfall:Enabled</c>.
/// </summary>
public sealed partial class ScryfallConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<ScryfallConnectorOptions> scryfallOptions,
    Lazy<IConnectorDataDirectory> connectorDataDirectory,
    IScryfallFileOpener fileOpener,
    TimeProvider timeProvider,
    ILogger<ScryfallConnector> logger) : ISnapshotPreparingConnector, INamedConnector
{
    private const int BlockBytes = 64 * 1024;
    private const long BytesPerMegabyte = 1_000_000;
    private const int GzipTrailerSizeBytes = 4;

    private static readonly JsonSerializerOptions StagedLineSerializerOptions = new();

    public static string StaticConnectorName => "Scryfall";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async Task<SnapshotPreparation> PrepareSnapshotAsync(ConnectorFetchContext context, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            LogPreparationSkippedWhileSwitchedOff(logger);
            return new SnapshotPreparation(SnapshotPreparationStatus.InProgress, context.ResumeCursor, 0, null, "the connector is switched off");
        }

        ScryfallConnectorOptions options = scryfallOptions.CurrentValue;
        DateTime stopAtUtc = deadlineUtc.AddSeconds(-options.StepSafetySeconds);
        string directory = connectorDataDirectory.Value.GetDirectory(ConnectorName);

        ScryfallPreparationCursor? cursor = ScryfallPreparationCursor.TryParse(context.ResumeCursor);
        if (cursor is null && !string.IsNullOrWhiteSpace(context.ResumeCursor))
        {
            LogUnreadableCursor(logger);
        }

        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);

        if (cursor is null || cursor.Phase == ScryfallPreparationPhase.Ready)
        {
            ScryfallBulkDataEntry entry = await ReadListingAsync(client, options, cancellationToken).ConfigureAwait(false);
            if (cursor is not null
                && string.Equals(cursor.UpdatedAt, entry.UpdatedAt, StringComparison.Ordinal)
                && File.Exists(new ScryfallSnapshotFiles(directory, cursor.Stamp).Staged))
            {
                return ReadyResult(cursor, $"unchanged since {cursor.UpdatedAt}; {cursor.StagedLines} prices");
            }

            cursor = ScryfallPreparationCursor.StartDownload(entry.UpdatedAt!, entry.JsonLinesDownloadUri!, entry.CompressedSize!.Value);
            LogPreparationStarted(logger, cursor.UpdatedAt, cursor.CompressedSize);
        }

        cursor = RepairFiles(directory, cursor);

        while (cursor.Phase != ScryfallPreparationPhase.Ready && IsBefore(stopAtUtc))
        {
            cursor = cursor.Phase switch
            {
                ScryfallPreparationPhase.Downloading => await DownloadAsync(client, options, directory, cursor, stopAtUtc, cancellationToken).ConfigureAwait(false),
                ScryfallPreparationPhase.Decompressing => await DecompressAsync(directory, cursor, stopAtUtc, cancellationToken).ConfigureAwait(false),
                ScryfallPreparationPhase.Reading => await ReadAsync(options, directory, cursor, stopAtUtc, cancellationToken).ConfigureAwait(false),
                _ => throw new InvalidOperationException($"Unknown phase {cursor.Phase}."),
            };
        }

        if (cursor.Phase == ScryfallPreparationPhase.Ready)
        {
            new ScryfallSnapshotFiles(directory, cursor.Stamp).DeleteAllButCompressedAndStaged();
            LogPreparationReady(logger, cursor.UpdatedAt, cursor.StagedLines);
            return ReadyResult(cursor, $"ready: {cursor.StagedLines} prices of the file updated {cursor.UpdatedAt}");
        }

        return ProgressResult(directory, cursor);
    }

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            LogPollSkippedWhileSwitchedOff(logger);
            yield break;
        }

        string directory = connectorDataDirectory.Value.GetDirectory(ConnectorName);
        string stagedPath = ScryfallSnapshotFiles.FindNewestStaged(directory)
            ?? throw new InvalidOperationException("The Scryfall connector has no complete staged file; prepare the snapshot first.");

        string stagedFileName = Path.GetFileName(stagedPath);
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        int emittedCount = 0;
        int skippedCount = 0;

        Stream stream = fileOpener.OpenRead(stagedPath, 0);
        await using (stream.ConfigureAwait(false))
        {
            using StreamReader reader = new(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, BlockBytes);
            while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                MarketplaceObservation? observation = ToObservation(line, observedAtUtc);
                if (observation is null)
                {
                    skippedCount++;
                    continue;
                }

                emittedCount++;
                yield return observation;
            }
        }

        LogFetchEmitted(logger, emittedCount, skippedCount, stagedFileName);
    }

    private static MarketplaceObservation? ToObservation(string line, DateTime observedAtUtc)
    {
        ScryfallStagedLine? staged;
        try
        {
            staged = JsonSerializer.Deserialize<ScryfallStagedLine>(line, StagedLineSerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        if (staged is null
            || string.IsNullOrEmpty(staged.MarketHashName)
            || !decimal.TryParse(staged.LowestPrice, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal price))
        {
            return null;
        }

        return new MarketplaceObservation(
            MarketHashName: staged.MarketHashName,
            ExternalItemIdentifier: staged.ExternalItemIdentifier,
            LowestPrice: price,
            CurrencyCode: "USD",
            Quantity: null,
            MedianPrice: null,
            HighestBuyOrderPrice: null,
            SalesCountLast24Hours: null,
            ListingUrl: null,
            ObservedAtUtc: observedAtUtc,
            NextResumeCursor: null);
    }

    private static SnapshotPreparation ReadyResult(ScryfallPreparationCursor cursor, string summary) =>
        new(SnapshotPreparationStatus.Ready, cursor.Serialize(), cursor.DecompressedBytes, cursor.DecompressedBytes, summary);

    private static SnapshotPreparation ProgressResult(string directory, ScryfallPreparationCursor cursor)
    {
        string serialized = cursor.Serialize();
        return cursor.Phase switch
        {
            ScryfallPreparationPhase.Downloading => new SnapshotPreparation(
                SnapshotPreparationStatus.InProgress,
                serialized,
                cursor.DownloadedBytes,
                cursor.CompressedSize,
                $"downloading {Megabytes(cursor.DownloadedBytes)} of {Megabytes(cursor.CompressedSize)} MB"),
            ScryfallPreparationPhase.Decompressing => new SnapshotPreparation(
                SnapshotPreparationStatus.InProgress,
                serialized,
                cursor.DecompressedBytes,
                null,
                $"decompressing {Megabytes(cursor.DecompressedBytes)} MB"),
            _ => new SnapshotPreparation(
                SnapshotPreparationStatus.InProgress,
                serialized,
                cursor.ReadBytes,
                Math.Max(cursor.DecompressedBytes, ScryfallSnapshotFiles.LengthOf(new ScryfallSnapshotFiles(directory, cursor.Stamp).Decompressed)),
                $"reading {Megabytes(cursor.ReadBytes)} of {Megabytes(cursor.DecompressedBytes)} MB"),
        };
    }

    private static long Megabytes(long bytes) => bytes / BytesPerMegabyte;

    private static ScryfallBulkDataEntry ValidateEntry(ScryfallBulkDataEntry? entry, string bulkDataType)
    {
        if (entry is null)
        {
            throw new InvalidDataException($"The Scryfall bulk-data listing has no entry of type {bulkDataType}.");
        }

        if (string.IsNullOrEmpty(entry.UpdatedAt)
            || !DateTimeOffset.TryParse(entry.UpdatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _))
        {
            throw new InvalidDataException($"The Scryfall bulk-data entry {bulkDataType} has no readable updated_at.");
        }

        if (!Uri.TryCreate(entry.JsonLinesDownloadUri, UriKind.Absolute, out Uri? downloadUri) || downloadUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidDataException($"The Scryfall bulk-data entry {bulkDataType} has no HTTPS jsonl_download_uri.");
        }

        if (entry.CompressedSize is not > GzipTrailerSizeBytes)
        {
            throw new InvalidDataException($"The Scryfall bulk-data entry {bulkDataType} has no usable compressed_size.");
        }

        return entry;
    }

    /// <summary>
    /// Makes the files agree with the cursor (task EXP-042 step 4): partial files are cut to the recorded length, and a
    /// phase whose input is missing or shorter than recorded starts again from the earliest phase whose input is complete.
    /// A complete file of a later phase that already exists (a recycle after a rename) moves the cursor on.
    /// </summary>
    private static ScryfallPreparationCursor RepairFiles(string directory, ScryfallPreparationCursor cursor)
    {
        ScryfallSnapshotFiles files = new(directory, cursor.Stamp);

        while (true)
        {
            if (File.Exists(files.Staged))
            {
                return cursor with { Phase = ScryfallPreparationPhase.Ready };
            }

            bool compressedComplete = ScryfallSnapshotFiles.LengthOf(files.Compressed) == cursor.CompressedSize;

            switch (cursor.Phase)
            {
                case ScryfallPreparationPhase.Downloading:
                    if (compressedComplete)
                    {
                        cursor = cursor with { Phase = ScryfallPreparationPhase.Decompressing, DownloadedBytes = cursor.CompressedSize, DecompressedBytes = 0 };
                        continue;
                    }

                    if (ScryfallSnapshotFiles.LengthOf(files.CompressedPartial) < cursor.DownloadedBytes)
                    {
                        files.DeleteFrom(ScryfallPreparationPhase.Downloading);
                        cursor = cursor with { DownloadedBytes = 0 };
                    }

                    ScryfallSnapshotFiles.SetLength(files.CompressedPartial, cursor.DownloadedBytes);
                    return cursor;

                case ScryfallPreparationPhase.Decompressing:
                    if (!compressedComplete)
                    {
                        cursor = ScryfallPreparationCursor.StartDownload(cursor.UpdatedAt, cursor.DownloadUri, cursor.CompressedSize);
                        files.DeleteFrom(ScryfallPreparationPhase.Downloading);
                        continue;
                    }

                    if (File.Exists(files.Decompressed))
                    {
                        cursor = cursor with
                        {
                            Phase = ScryfallPreparationPhase.Reading,
                            DecompressedBytes = ScryfallSnapshotFiles.LengthOf(files.Decompressed),
                            ReadBytes = 0,
                            StagedBytes = 0,
                            StagedLines = 0,
                        };
                        continue;
                    }

                    if (ScryfallSnapshotFiles.LengthOf(files.DecompressedPartial) < cursor.DecompressedBytes)
                    {
                        files.DeleteFrom(ScryfallPreparationPhase.Decompressing);
                        cursor = cursor with { DecompressedBytes = 0 };
                    }

                    ScryfallSnapshotFiles.SetLength(files.DecompressedPartial, cursor.DecompressedBytes);
                    return cursor;

                case ScryfallPreparationPhase.Reading:
                    if (ScryfallSnapshotFiles.LengthOf(files.Decompressed) != cursor.DecompressedBytes || !File.Exists(files.Decompressed))
                    {
                        files.DeleteFrom(ScryfallPreparationPhase.Decompressing);
                        cursor = cursor with { Phase = ScryfallPreparationPhase.Decompressing, DecompressedBytes = 0, ReadBytes = 0, StagedBytes = 0, StagedLines = 0 };
                        continue;
                    }

                    if (ScryfallSnapshotFiles.LengthOf(files.StagedPartial) < cursor.StagedBytes)
                    {
                        files.DeleteFrom(ScryfallPreparationPhase.Reading);
                        cursor = cursor with { ReadBytes = 0, StagedBytes = 0, StagedLines = 0 };
                    }

                    ScryfallSnapshotFiles.SetLength(files.StagedPartial, cursor.StagedBytes);
                    return cursor;

                default:
                    throw new InvalidOperationException($"The cursor phase {cursor.Phase} has no files to repair.");
            }
        }
    }

    private bool IsBefore(DateTime stopAtUtc) => timeProvider.GetUtcNow().UtcDateTime < stopAtUtc;

    private static async Task<ScryfallBulkDataEntry> ReadListingAsync(HttpClient client, ScryfallConnectorOptions options, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(options.BulkDataPath, UriKind.Relative));
        request.Headers.Accept.ParseAdd(options.ListingAcceptHeader);
        using HttpResponseMessage response = await client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        Stream body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (body.ConfigureAwait(false))
        {
            ScryfallBulkDataList? listing = await JsonSerializer
                .DeserializeAsync<ScryfallBulkDataList>(body, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            ScryfallBulkDataEntry? entry = listing?.Data?.FirstOrDefault(candidate => string.Equals(candidate.Type, options.BulkDataType, StringComparison.Ordinal));
            return ValidateEntry(entry, options.BulkDataType);
        }
    }

    /// <summary>Phase <c>Downloading</c> (task EXP-042 step 4 (b)): one <c>Range</c> block, streamed to disk.</summary>
    private async Task<ScryfallPreparationCursor> DownloadAsync(
        HttpClient client,
        ScryfallConnectorOptions options,
        string directory,
        ScryfallPreparationCursor cursor,
        DateTime stopAtUtc,
        CancellationToken cancellationToken)
    {
        ScryfallSnapshotFiles files = new(directory, cursor.Stamp);
        long start = cursor.DownloadedBytes;
        long end = Math.Min(start + (options.DownloadChunkKilobytes * 1024L), cursor.CompressedSize) - 1;

        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(cursor.DownloadUri, UriKind.Absolute));
        request.Headers.Range = new RangeHeaderValue(start, end);
        request.Headers.Accept.ParseAdd(options.DownloadAcceptHeader);
        using HttpResponseMessage response = await client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return await RestartAfterSupersededFileAsync(client, options, directory, cursor, cancellationToken).ConfigureAwait(false);
        }

        if (response.StatusCode != HttpStatusCode.PartialContent)
        {
            throw new InvalidDataException(string.Create(
                CultureInfo.InvariantCulture,
                $"The Scryfall download answered HTTP {(int)response.StatusCode} to a Range request; 206 is required."));
        }

        if (response.Content.Headers.ContentEncoding.Count > 0)
        {
            throw new InvalidDataException(
                $"The Scryfall download carries Content-Encoding {string.Join(", ", response.Content.Headers.ContentEncoding)}; byte positions would not be file positions.");
        }

        ContentRangeHeaderValue? contentRange = response.Content.Headers.ContentRange;
        if (contentRange is not { From: { } from, To: { } to, Length: { } total }
            || from != start
            || total != cursor.CompressedSize
            || to < from
            || to > end)
        {
            throw new InvalidDataException(string.Create(
                CultureInfo.InvariantCulture,
                $"The Scryfall download answered Content-Range '{contentRange}' to the request for bytes {start}-{end} of {cursor.CompressedSize}."));
        }

        long expected = to - from + 1;
        long received = 0;
        bool deadlineReached = false;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BlockBytes);
        try
        {
            Stream body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using (body.ConfigureAwait(false))
            {
                FileStream file = new(files.CompressedPartial, FileMode.Open, FileAccess.Write, FileShare.None, BlockBytes, FileOptions.Asynchronous);
                await using (file.ConfigureAwait(false))
                {
                    file.Seek(start, SeekOrigin.Begin);
                    while (received < expected)
                    {
                        int wanted = (int)Math.Min(BlockBytes, expected - received);
                        int read = await body.ReadAsync(buffer.AsMemory(0, wanted), cancellationToken).ConfigureAwait(false);
                        if (read == 0)
                        {
                            break;
                        }

                        await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                        received += read;
                        if (!IsBefore(stopAtUtc))
                        {
                            deadlineReached = true;
                            break;
                        }
                    }

                    if (!deadlineReached)
                    {
                        if (received < expected)
                        {
                            throw new IOException(string.Create(
                                CultureInfo.InvariantCulture,
                                $"The Scryfall download ended after {received} of {expected} bytes of the block."));
                        }

                        if (await body.ReadAsync(buffer.AsMemory(0, 1), cancellationToken).ConfigureAwait(false) > 0)
                        {
                            throw new InvalidDataException("The Scryfall download sent more bytes than its Content-Range names.");
                        }
                    }

                    await file.FlushAsync(cancellationToken).ConfigureAwait(false);
                    file.Flush(flushToDisk: true);
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        long length = start + received;
        cursor = cursor with { DownloadedBytes = length };
        if (length < cursor.CompressedSize)
        {
            return cursor;
        }

        File.Move(files.CompressedPartial, files.Compressed, overwrite: true);
        ScryfallSnapshotFiles.SetLength(files.DecompressedPartial, 0);
        return cursor with { Phase = ScryfallPreparationPhase.Decompressing, DecompressedBytes = 0 };
    }

    private async Task<ScryfallPreparationCursor> RestartAfterSupersededFileAsync(
        HttpClient client,
        ScryfallConnectorOptions options,
        string directory,
        ScryfallPreparationCursor cursor,
        CancellationToken cancellationToken)
    {
        new ScryfallSnapshotFiles(directory, cursor.Stamp).DeleteFrom(ScryfallPreparationPhase.Downloading);
        LogDownloadSuperseded(logger, cursor.DownloadUri);

        ScryfallBulkDataEntry entry = await ReadListingAsync(client, options, cancellationToken).ConfigureAwait(false);
        if (string.Equals(entry.JsonLinesDownloadUri, cursor.DownloadUri, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"The Scryfall download {cursor.DownloadUri} answered 404 and the listing still names it.");
        }

        ScryfallPreparationCursor fresh = ScryfallPreparationCursor.StartDownload(entry.UpdatedAt!, entry.JsonLinesDownloadUri!, entry.CompressedSize!.Value);
        LogPreparationStarted(logger, fresh.UpdatedAt, fresh.CompressedSize);
        return RepairFiles(directory, fresh);
    }

    /// <summary>
    /// Phase <c>Decompressing</c> (task EXP-042 step 4 (c)): decompresses from the start of the gzip file, skips what
    /// earlier calls wrote, and appends the following output until the deadline.
    /// </summary>
    private async Task<ScryfallPreparationCursor> DecompressAsync(
        string directory,
        ScryfallPreparationCursor cursor,
        DateTime stopAtUtc,
        CancellationToken cancellationToken)
    {
        ScryfallSnapshotFiles files = new(directory, cursor.Stamp);
        long skip = cursor.DecompressedBytes;
        long written = 0;
        bool endOfStream = false;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BlockBytes);
        try
        {
            Stream compressed = fileOpener.OpenRead(files.Compressed, 0);
            await using (compressed.ConfigureAwait(false))
            {
                GZipStream gzip = new(compressed, CompressionMode.Decompress);
                await using (gzip.ConfigureAwait(false))
                {
                    long skipped = 0;
                    while (skipped < skip)
                    {
                        int read = await gzip.ReadAsync(buffer.AsMemory(0, (int)Math.Min(BlockBytes, skip - skipped)), cancellationToken).ConfigureAwait(false);
                        if (read == 0)
                        {
                            throw new InvalidDataException("The decompressed Scryfall file is shorter than the cursor records.");
                        }

                        skipped += read;
                    }

                    if (skip > 0 && !IsBefore(stopAtUtc))
                    {
                        throw new TimeoutException(string.Create(
                            CultureInfo.InvariantCulture,
                            $"Skipping the {skip} bytes already decompressed used the whole step; the decompression no longer fits in one step."));
                    }

                    FileStream output = new(files.DecompressedPartial, FileMode.Open, FileAccess.Write, FileShare.None, BlockBytes, FileOptions.Asynchronous);
                    await using (output.ConfigureAwait(false))
                    {
                        output.Seek(skip, SeekOrigin.Begin);
                        while (true)
                        {
                            int read = await gzip.ReadAsync(buffer.AsMemory(0, BlockBytes), cancellationToken).ConfigureAwait(false);
                            if (read == 0)
                            {
                                endOfStream = true;
                                break;
                            }

                            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                            written += read;
                            if (!IsBefore(stopAtUtc))
                            {
                                break;
                            }
                        }

                        await output.FlushAsync(cancellationToken).ConfigureAwait(false);
                        output.Flush(flushToDisk: true);
                    }
                }
            }
        }
        catch (InvalidDataException)
        {
            DeleteInvalidCompressedFile(files);
            throw;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        long total = skip + written;
        if (!endOfStream)
        {
            return cursor with { DecompressedBytes = total };
        }

        // GZipStream ends silently at the end of a truncated file, so the gzip trailer's size (the length modulo 2^32) is checked.
        if (ReadGzipTrailerSize(files.Compressed) != unchecked((uint)total))
        {
            DeleteInvalidCompressedFile(files);
            throw new InvalidDataException("The Scryfall gzip file ends early: its decompressed length does not match the size in its trailer.");
        }

        byte? firstByte = await ReadFirstNonBlankByteAsync(files.DecompressedPartial, cancellationToken).ConfigureAwait(false);
        if (firstByte != (byte)'{')
        {
            DeleteInvalidCompressedFile(files);
            throw new InvalidDataException(firstByte == (byte)'['
                ? "The decompressed Scryfall file begins with '[': the format is a JSON array, not JSON Lines (verification point V4)."
                : "The decompressed Scryfall file does not begin with a JSON object (verification point V4).");
        }

        File.Move(files.DecompressedPartial, files.Decompressed, overwrite: true);
        ScryfallSnapshotFiles.SetLength(files.StagedPartial, 0);
        return cursor with
        {
            Phase = ScryfallPreparationPhase.Reading,
            DecompressedBytes = total,
            ReadBytes = 0,
            StagedBytes = 0,
            StagedLines = 0,
        };
    }

    private static uint ReadGzipTrailerSize(string compressedPath)
    {
        using FileStream stream = new(compressedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        Span<byte> trailer = stackalloc byte[GzipTrailerSizeBytes];
        stream.Seek(-GzipTrailerSizeBytes, SeekOrigin.End);
        stream.ReadExactly(trailer);
        return BinaryPrimitives.ReadUInt32LittleEndian(trailer);
    }

    private async Task<byte?> ReadFirstNonBlankByteAsync(string path, CancellationToken cancellationToken)
    {
        Stream stream = fileOpener.OpenRead(path, 0);
        await using (stream.ConfigureAwait(false))
        {
            byte[] buffer = new byte[256];
            while (true)
            {
                int read = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    return null;
                }

                foreach (byte value in buffer.AsSpan(0, read))
                {
                    if (value is not ((byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
                    {
                        return value;
                    }
                }
            }
        }
    }

    private static void DeleteInvalidCompressedFile(ScryfallSnapshotFiles files)
    {
        File.Delete(files.Compressed);
        File.Delete(files.DecompressedPartial);
        File.Delete(files.StagedPartial);
    }

    /// <summary>
    /// Phase <c>Reading</c> (task EXP-042 step 4 (d)): reads lines from <c>ReadBytes</c>, splitting at <c>\n</c> itself so
    /// that every position is a byte position, and appends one staged line per usable printing.
    /// </summary>
    private async Task<ScryfallPreparationCursor> ReadAsync(
        ScryfallConnectorOptions options,
        string directory,
        ScryfallPreparationCursor cursor,
        DateTime stopAtUtc,
        CancellationToken cancellationToken)
    {
        ScryfallSnapshotFiles files = new(directory, cursor.Stamp);
        int maximumLineBytes = options.MaximumLineKilobytes * 1024;
        long readBytes = cursor.ReadBytes;
        long stagedLines = cursor.StagedLines;
        long stagedBytes;
        int skippedLines = 0;
        bool endOfFile = false;
        ArrayBufferWriter<byte> line = new(BlockBytes);
        byte[] block = ArrayPool<byte>.Shared.Rent(BlockBytes);
        try
        {
            Stream input = fileOpener.OpenRead(files.Decompressed, cursor.ReadBytes);
            await using (input.ConfigureAwait(false))
            {
                FileStream staged = new(files.StagedPartial, FileMode.Open, FileAccess.Write, FileShare.None, BlockBytes, FileOptions.Asynchronous);
                await using (staged.ConfigureAwait(false))
                {
                    staged.Seek(cursor.StagedBytes, SeekOrigin.Begin);
                    long blockStart = cursor.ReadBytes;
                    bool stop = false;
                    while (!stop)
                    {
                        int read = await input.ReadAsync(block.AsMemory(0, BlockBytes), cancellationToken).ConfigureAwait(false);
                        if (read == 0)
                        {
                            endOfFile = true;
                            break;
                        }

                        int offset = 0;
                        while (offset < read)
                        {
                            int newline = block.AsSpan(offset, read - offset).IndexOf((byte)'\n');
                            int segmentLength = newline < 0 ? read - offset : newline;
                            if (line.WrittenCount + segmentLength > maximumLineBytes)
                            {
                                throw InvalidFile($"a line is longer than {options.MaximumLineKilobytes} kilobytes");
                            }

                            line.Write(block.AsSpan(offset, segmentLength));
                            if (newline < 0)
                            {
                                break;
                            }

                            offset += newline + 1;
                            if (!await ProcessLineAsync(line.WrittenMemory, staged, cancellationToken).ConfigureAwait(false))
                            {
                                skippedLines++;
                            }
                            else
                            {
                                stagedLines++;
                            }

                            line.ResetWrittenCount();
                            readBytes = blockStart + offset;
                            if (!IsBefore(stopAtUtc))
                            {
                                stop = true;
                                break;
                            }
                        }

                        blockStart += read;
                    }

                    if (endOfFile)
                    {
                        if (line.WrittenCount > 0)
                        {
                            if (await ProcessLineAsync(line.WrittenMemory, staged, cancellationToken).ConfigureAwait(false))
                            {
                                stagedLines++;
                            }
                            else
                            {
                                skippedLines++;
                            }
                        }

                        readBytes = blockStart;
                    }

                    await staged.FlushAsync(cancellationToken).ConfigureAwait(false);
                    staged.Flush(flushToDisk: true);
                    stagedBytes = staged.Length;
                }
            }
        }
        catch (InvalidDataException)
        {
            // The streams are closed here, so the files can be deleted on Windows too.
            File.Delete(files.Decompressed);
            File.Delete(files.DecompressedPartial);
            File.Delete(files.StagedPartial);
            throw;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(block);
        }

        LogLinesRead(logger, stagedLines - cursor.StagedLines, skippedLines);
        cursor = cursor with { ReadBytes = readBytes, StagedBytes = stagedBytes, StagedLines = stagedLines };
        if (!endOfFile)
        {
            return cursor;
        }

        File.Move(files.StagedPartial, files.Staged, overwrite: true);
        return cursor with { Phase = ScryfallPreparationPhase.Ready };
    }

    /// <summary>Parses one line; returns true when it was a usable printing and a staged line was written.</summary>
    private static async Task<bool> ProcessLineAsync(ReadOnlyMemory<byte> line, Stream staged, CancellationToken cancellationToken)
    {
        ReadOnlyMemory<byte> content = line;
        if (content.Length > 0 && content.Span[^1] == (byte)'\r')
        {
            content = content[..^1];
        }

        if (content.Span.Trim(" \t\r"u8).IsEmpty)
        {
            return false;
        }

        ScryfallCardLine? card;
        try
        {
            card = JsonSerializer.Deserialize<ScryfallCardLine>(content.Span);
        }
        catch (JsonException exception)
        {
            throw InvalidFile($"a line is not one JSON object ({exception.Message})");
        }

        if (card is null)
        {
            throw InvalidFile("a line is not one JSON object");
        }

        ScryfallStagedLine? stagedLine = ScryfallCardSelection.ToStagedLine(card);
        if (stagedLine is null)
        {
            return false;
        }

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(stagedLine, StagedLineSerializerOptions);
        await staged.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        staged.WriteByte((byte)'\n');
        return true;
    }

    /// <summary>
    /// An invalid decompressed file. <see cref="ReadAsync"/> then deletes it, its partial files and the staged partial and
    /// keeps the gzip file, so the next call decompresses again from the start.
    /// </summary>
    private static InvalidDataException InvalidFile(string reason) =>
        new($"The decompressed Scryfall file is invalid: {reason}.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Scryfall preparation skipped: the connector is switched off")]
    private static partial void LogPreparationSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Scryfall poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The stored Scryfall resume cursor cannot be read; the preparation starts again from the listing")]
    private static partial void LogUnreadableCursor(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Scryfall preparation of the file updated {UpdatedAt} started ({CompressedSize} bytes compressed)")]
    private static partial void LogPreparationStarted(ILogger logger, string updatedAt, long compressedSize);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Scryfall download {DownloadUri} answered 404; the listing is read again")]
    private static partial void LogDownloadSuperseded(ILogger logger, string downloadUri);

    [LoggerMessage(Level = LogLevel.Information, Message = "Scryfall reading staged {StagedLineCount} printings and skipped {SkippedLineCount} lines in this step")]
    private static partial void LogLinesRead(ILogger logger, long stagedLineCount, int skippedLineCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Scryfall snapshot of the file updated {UpdatedAt} is ready with {StagedLineCount} prices")]
    private static partial void LogPreparationReady(ILogger logger, string updatedAt, long stagedLineCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Scryfall fetch emitted {ObservationCount} observations and skipped {SkippedLineCount} lines from {StagedFileName}")]
    private static partial void LogFetchEmitted(ILogger logger, int observationCount, int skippedLineCount, string stagedFileName);
}
