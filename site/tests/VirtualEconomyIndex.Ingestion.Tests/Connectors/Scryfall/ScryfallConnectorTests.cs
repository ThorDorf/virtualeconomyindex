using System.Text;
using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Scryfall;

public sealed class ScryfallConnectorTests
{
    private const string FirstCompressedName = "default-cards-" + ScryfallTestContext.FirstStamp + ".jsonl.gz";
    private const string FirstDecompressedName = "default-cards-" + ScryfallTestContext.FirstStamp + ".jsonl";
    private const string FirstStagedName = "staged-" + ScryfallTestContext.FirstStamp + ".jsonl";

    /// <summary>The fixture has 200 lines; lines 3 to 8 are the six edge cases that yield no observation.</summary>
    private const int UsablePrintingCount = 194;

    [Fact]
    public async Task The_file_is_downloaded_decompressed_and_read_over_several_steps_of_every_phase()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();

        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync();

        List<SnapshotPreparation> inProgress = results[..^1];
        Assert.All(inProgress, result => Assert.Equal(SnapshotPreparationStatus.InProgress, result.Status));
        Assert.Equal(SnapshotPreparationStatus.Ready, results[^1].Status);
        List<ScryfallPreparationCursor> cursors = [.. inProgress.Select(ScryfallTestContext.CursorOf)];
        Assert.Contains(cursors, cursor => cursor.Phase == ScryfallPreparationPhase.Downloading);
        Assert.True(cursors.Count(cursor => cursor.Phase == ScryfallPreparationPhase.Decompressing) >= 2);
        Assert.True(cursors.Count(cursor => cursor.Phase == ScryfallPreparationPhase.Reading) >= 2);
        Assert.Equal(cursors.OrderBy(cursor => cursor.Phase).ToList(), cursors);
        AssertGrowing(cursors.Where(cursor => cursor.Phase == ScryfallPreparationPhase.Downloading).Select(cursor => cursor.DownloadedBytes));
        AssertGrowing(cursors.Where(cursor => cursor.Phase == ScryfallPreparationPhase.Decompressing).Select(cursor => cursor.DecompressedBytes));
        AssertGrowing(cursors.Where(cursor => cursor.Phase == ScryfallPreparationPhase.Reading).Select(cursor => cursor.ReadBytes));
        Assert.All(results, result => Assert.True(result.ResumeCursor!.Length <= SnapshotPreparation.MaximumResumeCursorLength));

        SnapshotPreparation downloading = inProgress.First(result => ScryfallTestContext.CursorOf(result).Phase == ScryfallPreparationPhase.Downloading);
        Assert.StartsWith("downloading ", downloading.Summary, StringComparison.Ordinal);
        Assert.Equal(ScryfallTestContext.CursorOf(downloading).CompressedSize, downloading.TotalUnits);
        SnapshotPreparation decompressing = inProgress.First(result => ScryfallTestContext.CursorOf(result).Phase == ScryfallPreparationPhase.Decompressing);
        Assert.StartsWith("decompressing ", decompressing.Summary, StringComparison.Ordinal);
        Assert.Null(decompressing.TotalUnits);
        SnapshotPreparation reading = inProgress.First(result => ScryfallTestContext.CursorOf(result).Phase == ScryfallPreparationPhase.Reading);
        Assert.StartsWith("reading ", reading.Summary, StringComparison.Ordinal);
        Assert.Equal(ScryfallTestContext.ExtractBytes.LongLength, reading.TotalUnits);

        ScryfallPreparationCursor ready = ScryfallTestContext.CursorOf(results[^1]);
        Assert.Equal(ScryfallPreparationPhase.Ready, ready.Phase);
        Assert.Equal(UsablePrintingCount, ready.StagedLines);
        Assert.Equal(ScryfallTestContext.ExtractBytes.LongLength, ready.ReadBytes);
    }

    [Fact]
    public async Task Every_download_request_asks_for_the_next_block_with_the_configured_headers()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();

        await context.PrepareUntilReadyAsync();

        byte[] compressed = ScryfallTestContext.Compress(ScryfallTestContext.ExtractBytes);
        List<HttpRequestMessage> requests = [.. context.Server.DownloadRequests];
        Assert.Equal((compressed.Length + 8191) / 8192, requests.Count);
        for (int index = 0; index < requests.Count; index++)
        {
            System.Net.Http.Headers.RangeItemHeaderValue range = requests[index].Headers.Range!.Ranges.Single();
            Assert.Equal(index * 8192L, range.From);
            Assert.Equal(Math.Min(((index + 1) * 8192L) - 1, compressed.Length - 1), range.To);
            Assert.Equal("application/gzip", requests[index].Headers.Accept.Single().MediaType);
        }

        HttpRequestMessage listing = Assert.Single(context.RecordedResponses.ReceivedRequests);
        Assert.Equal("application/json", listing.Headers.Accept.Single().MediaType);
        Assert.Equal(new Uri("https://api.scryfall.com/bulk-data"), listing.RequestUri);
    }

    [Fact]
    public async Task Fetch_after_ready_yields_one_dollar_observation_per_usable_printing()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync();
        int requestsBeforeFetch = context.Server.DownloadRequests.Count + context.RecordedResponses.ReceivedRequests.Count;
        DateTime fetchedAtUtc = context.TimeProvider.GetUtcNow().UtcDateTime;

        List<MarketplaceObservation> observations = await context.FetchAllAsync(results[^1].ResumeCursor);

        Assert.Equal(requestsBeforeFetch, context.Server.DownloadRequests.Count + context.RecordedResponses.ReceivedRequests.Count);
        Assert.Equal(UsablePrintingCount, observations.Count);
        Assert.All(observations, observation =>
        {
            Assert.Equal("USD", observation.CurrencyCode);
            Assert.NotNull(observation.LowestPrice);
            Assert.Null(observation.Quantity);
            Assert.Null(observation.MedianPrice);
            Assert.Null(observation.HighestBuyOrderPrice);
            Assert.Null(observation.SalesCountLast24Hours);
            Assert.Null(observation.ListingUrl);
            Assert.Null(observation.NextResumeCursor);
            Assert.False(string.IsNullOrEmpty(observation.ExternalItemIdentifier));
            Assert.True(observation.ObservedAtUtc > fetchedAtUtc);
            Assert.True(MarketplaceObservationValidator.IsValid(observation, out string reason), reason);
        });

        MarketplaceObservation alpha = Assert.Single(observations, observation => observation.MarketHashName == "Lightning Bolt (lea 161)");
        Assert.Equal(452.99m, alpha.LowestPrice);
        MarketplaceObservation magic2010 = Assert.Single(observations, observation => observation.MarketHashName == "Lightning Bolt (m10 146)");
        Assert.Equal(1.07m, magic2010.LowestPrice);
        Assert.Equal("e08ebb7f-b55c-57df-a5e0-006ae3e30b44", magic2010.ExternalItemIdentifier);
    }

    [Theory]
    [InlineData("Counterspell (cmm 81)")]
    [InlineData("Serra Angel (dmu 33)")]
    [InlineData("Llanowar Elves (dmu 168)")]
    [InlineData("Soldier (one 2)")]
    [InlineData("Shivan Dragon (woe A1)")]
    [InlineData("Sol Ring (cmm 396)")]
    public async Task Null_price_foil_only_non_English_token_art_series_and_digital_printings_yield_nothing(string marketHashName)
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync();

        List<MarketplaceObservation> observations = await context.FetchAllAsync(results[^1].ResumeCursor);

        Assert.DoesNotContain(observations, observation => observation.MarketHashName == marketHashName);
    }

    [Fact]
    public async Task Decompression_resumed_across_steps_gives_the_same_file_as_one_uninterrupted_decompression()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        string? cursor = null;
        byte[]? decompressed = null;
        int decompressingSteps = 0;
        for (int step = 0; step < 1000 && decompressed is null; step++)
        {
            SnapshotPreparation result = await context.PrepareAsync(cursor);
            cursor = result.ResumeCursor;
            ScryfallPreparationPhase phase = ScryfallTestContext.CursorOf(result).Phase;
            if (phase == ScryfallPreparationPhase.Decompressing)
            {
                decompressingSteps++;
            }
            else if (phase == ScryfallPreparationPhase.Reading)
            {
                decompressed = File.ReadAllBytes(context.PathOf(FirstDecompressedName));
            }
        }

        Assert.True(decompressingSteps >= 2);
        Assert.Equal(ScryfallTestContext.ExtractBytes, decompressed);
    }

    [Fact]
    public async Task Each_step_repeated_with_its_older_cursor_leaves_the_same_files_and_the_same_final_staged_file()
    {
        Dictionary<string, string?> smallBlocks = new() { ["Connectors:Scryfall:DownloadChunkKilobytes"] = "2" };
        byte[] referenceStaged;
        using (ScryfallTestContext reference = ScryfallTestContext.Create(smallBlocks))
        {
            await reference.PrepareUntilReadyAsync();
            referenceStaged = File.ReadAllBytes(reference.PathOf(FirstStagedName));
        }

        using ScryfallTestContext context = ScryfallTestContext.Create(smallBlocks);
        string? cursor = null;
        HashSet<ScryfallPreparationPhase> repeatedWithinPhase = [];
        SnapshotPreparation result;
        do
        {
            ScryfallPreparationPhase? olderPhase = cursor is null ? null : ScryfallPreparationCursor.TryParse(cursor)!.Phase;
            result = await context.PrepareAsync(cursor);
            SortedDictionary<string, byte[]> filesAfterFirst = context.FolderContents();

            // A recycle after the step: the runner never stored the answer, so the same step runs again with the older cursor.
            SnapshotPreparation repeated = await context.PrepareAsync(cursor);
            SortedDictionary<string, byte[]> filesAfterRepeat = context.FolderContents();

            if (olderPhase is { } phase && phase == ScryfallTestContext.CursorOf(result).Phase && result.Status == SnapshotPreparationStatus.InProgress)
            {
                Assert.Equal(result.ResumeCursor, repeated.ResumeCursor);
                Assert.Equal(filesAfterFirst.Keys, filesAfterRepeat.Keys);
                foreach (string name in filesAfterFirst.Keys)
                {
                    Assert.Equal(filesAfterFirst[name], filesAfterRepeat[name]);
                }

                repeatedWithinPhase.Add(phase);
            }

            result = repeated;
            cursor = repeated.ResumeCursor;
        }
        while (result.Status != SnapshotPreparationStatus.Ready);

        Assert.Equal([ScryfallPreparationPhase.Downloading, ScryfallPreparationPhase.Decompressing, ScryfallPreparationPhase.Reading], repeatedWithinPhase.Order());
        Assert.Equal(referenceStaged, File.ReadAllBytes(context.PathOf(FirstStagedName)));
        Assert.Equal([FirstCompressedName, FirstStagedName], context.FolderContents().Keys);
    }

    [Fact]
    public async Task A_complete_preparation_leaves_only_the_newest_gzip_file_and_staged_file_and_reads_every_file_forward_only()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();

        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync();
        await context.FetchAllAsync(results[^1].ResumeCursor);

        SortedDictionary<string, byte[]> files = context.FolderContents();
        Assert.Equal([FirstCompressedName, FirstStagedName], files.Keys);
        Assert.Equal(ScryfallTestContext.Compress(ScryfallTestContext.ExtractBytes), files[FirstCompressedName]);
        Assert.Equal(UsablePrintingCount, Encoding.UTF8.GetString(files[FirstStagedName]).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Contains(FirstCompressedName, context.FileOpener.OpenedFileNames);
        Assert.Contains(FirstDecompressedName, context.FileOpener.OpenedFileNames);
        Assert.Contains(FirstStagedName, context.FileOpener.OpenedFileNames);
        Assert.DoesNotContain(Directory.EnumerateFileSystemEntries(context.RootDirectory), path =>
            Path.GetFileName(path) is not ("Scryfall" or "listing"));
    }

    [Fact]
    public async Task An_unchanged_file_downloads_nothing_and_is_ready_at_once_with_the_same_snapshot()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        List<SnapshotPreparation> first = await context.PrepareUntilReadyAsync();
        List<MarketplaceObservation> firstObservations = await context.FetchAllAsync(first[^1].ResumeCursor);
        int downloadsBefore = context.Server.DownloadRequests.Count;

        SnapshotPreparation again = await context.PrepareAsync(first[^1].ResumeCursor);

        Assert.Equal(SnapshotPreparationStatus.Ready, again.Status);
        Assert.Equal(first[^1].ResumeCursor, again.ResumeCursor);
        Assert.Equal(downloadsBefore, context.Server.DownloadRequests.Count);
        Assert.Equal(2, context.RecordedResponses.ReceivedRequests.Count);
        List<MarketplaceObservation> secondObservations = await context.FetchAllAsync(again.ResumeCursor);
        Assert.Equal(
            firstObservations.Select(observation => (observation.MarketHashName, observation.ExternalItemIdentifier, observation.LowestPrice)),
            secondObservations.Select(observation => (observation.MarketHashName, observation.ExternalItemIdentifier, observation.LowestPrice)));
    }

    [Fact]
    public async Task A_new_file_is_downloaded_while_the_previous_one_is_kept_until_the_new_staged_file_is_ready()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        List<SnapshotPreparation> first = await context.PrepareUntilReadyAsync();

        byte[] changed = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ScryfallTestContext.ExtractBytes).Replace("\"usd\":\"1.07\"", "\"usd\":\"1.15\"", StringComparison.Ordinal));
        const string SecondPath = "/default-cards/default-cards-20261221091002.jsonl.gz";
        context.Publish("2026-12-21T09:10:02.004+00:00", SecondPath, ScryfallTestContext.Compress(changed));
        context.Server.Remove(ScryfallTestContext.FirstDownloadPath);

        SnapshotPreparation step = await context.PrepareAsync(first[^1].ResumeCursor);
        Assert.Equal(SnapshotPreparationStatus.InProgress, step.Status);
        Assert.Equal("2026-12-21T09:10:02.004+00:00", ScryfallTestContext.CursorOf(step).UpdatedAt);
        Assert.Contains(FirstCompressedName, context.FolderContents().Keys);
        Assert.Contains(FirstStagedName, context.FolderContents().Keys);

        List<SnapshotPreparation> second = await context.PrepareUntilReadyAsync(step.ResumeCursor);

        Assert.Equal(["default-cards-20261221091002.jsonl.gz", "staged-20261221091002.jsonl"], context.FolderContents().Keys);
        List<MarketplaceObservation> observations = await context.FetchAllAsync(second[^1].ResumeCursor);
        Assert.Equal(1.15m, Assert.Single(observations, observation => observation.MarketHashName == "Lightning Bolt (m10 146)").LowestPrice);
    }

    [Fact]
    public async Task A_200_answer_to_a_range_request_fails_the_step_and_advances_nothing()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        context.Server.Mode = ScryfallDownloadServerMode.IgnoreRange;

        (string? cursorBeforeFailure, Exception failure) = await StepUntilFailureAsync(context);

        Assert.IsType<InvalidDataException>(failure);
        Assert.Equal(0, ScryfallPreparationCursor.TryParse(cursorBeforeFailure)?.DownloadedBytes ?? 0);
        Assert.DoesNotContain(context.FolderContents().Values, content => content.Length > 0);
        context.Server.Mode = ScryfallDownloadServerMode.Normal;
        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync(cursorBeforeFailure);
        Assert.Equal(UsablePrintingCount, ScryfallTestContext.CursorOf(results[^1]).StagedLines);
    }

    [Fact]
    public async Task A_response_with_content_encoding_fails_the_step()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        context.Server.Mode = ScryfallDownloadServerMode.ContentEncoding;

        (_, Exception failure) = await StepUntilFailureAsync(context);

        InvalidDataException exception = Assert.IsType<InvalidDataException>(failure);

        Assert.Contains("Content-Encoding", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_wrong_content_range_total_fails_the_step()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        context.Server.Mode = ScryfallDownloadServerMode.WrongTotal;

        (_, Exception failure) = await StepUntilFailureAsync(context);

        InvalidDataException exception = Assert.IsType<InvalidDataException>(failure);

        Assert.Contains("Content-Range", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_truncated_gzip_file_is_deleted_and_the_next_step_downloads_it_again()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        byte[] compressed = ScryfallTestContext.Compress(ScryfallTestContext.ExtractBytes);
        byte[] truncated = compressed[..(compressed.Length / 2)];
        context.Publish(ScryfallTestContext.FirstUpdatedAt, ScryfallTestContext.FirstDownloadPath, truncated);

        (string? cursorBeforeFailure, Exception failure) = await StepUntilFailureAsync(context);

        Assert.IsType<InvalidDataException>(failure);
        Assert.Equal(ScryfallPreparationPhase.Decompressing, ScryfallPreparationCursor.TryParse(cursorBeforeFailure)!.Phase);
        Assert.DoesNotContain(FirstCompressedName, context.FolderContents().Keys);

        int downloadsBefore = context.Server.DownloadRequests.Count;
        SnapshotPreparation next = await context.PrepareAsync(cursorBeforeFailure);
        Assert.Equal(0L, context.Server.DownloadRequests[downloadsBefore].Headers.Range!.Ranges.Single().From);
        Assert.NotEqual(SnapshotPreparationStatus.Ready, next.Status);
    }

    [Fact]
    public async Task A_decompressed_file_that_begins_with_a_bracket_is_a_format_change()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        byte[] array = Encoding.UTF8.GetBytes("[\n" + Encoding.UTF8.GetString(ScryfallTestContext.ExtractBytes[..2000]) + "\n]\n");
        context.Publish(ScryfallTestContext.FirstUpdatedAt, ScryfallTestContext.FirstDownloadPath, ScryfallTestContext.Compress(array));

        (_, Exception failure) = await StepUntilFailureAsync(context);

        InvalidDataException exception = Assert.IsType<InvalidDataException>(failure);
        Assert.Contains("'['", exception.Message, StringComparison.Ordinal);
        Assert.Empty(context.FolderContents());
    }

    [Fact]
    public async Task A_line_that_is_not_a_json_object_deletes_the_decompressed_file_and_keeps_the_gzip_file()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        byte[] content = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ScryfallTestContext.ExtractBytes) + "[1,2,3]\n");
        context.Publish(ScryfallTestContext.FirstUpdatedAt, ScryfallTestContext.FirstDownloadPath, ScryfallTestContext.Compress(content));

        (string? cursorBeforeFailure, Exception failure) = await StepUntilFailureAsync(context);

        Assert.IsType<InvalidDataException>(failure);
        Assert.Equal(ScryfallPreparationPhase.Reading, ScryfallPreparationCursor.TryParse(cursorBeforeFailure)!.Phase);
        Assert.Equal([FirstCompressedName], context.FolderContents().Keys);

        int downloadsBefore = context.Server.DownloadRequests.Count;
        SnapshotPreparation next = await context.PrepareAsync(cursorBeforeFailure);
        Assert.Equal(downloadsBefore, context.Server.DownloadRequests.Count);
        Assert.Contains(ScryfallTestContext.CursorOf(next).Phase, new[] { ScryfallPreparationPhase.Decompressing, ScryfallPreparationPhase.Reading });
    }

    [Fact]
    public async Task A_line_longer_than_the_maximum_is_an_invalid_file()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create(new Dictionary<string, string?>
        {
            ["Connectors:Scryfall:MaximumLineKilobytes"] = "1",
        });

        (_, Exception failure) = await StepUntilFailureAsync(context);

        InvalidDataException exception = Assert.IsType<InvalidDataException>(failure);
        Assert.Contains("longer than 1 kilobytes", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Carriage_returns_and_blank_lines_are_ignored_and_a_last_line_without_newline_is_read()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        string[] lines = Encoding.UTF8.GetString(ScryfallTestContext.ExtractBytes).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        string content = "\n  \r\n" + string.Join("\r\n\r\n", lines);
        context.Publish(ScryfallTestContext.FirstUpdatedAt, ScryfallTestContext.FirstDownloadPath, ScryfallTestContext.Compress(Encoding.UTF8.GetBytes(content)));

        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync();

        Assert.Equal(UsablePrintingCount, ScryfallTestContext.CursorOf(results[^1]).StagedLines);
        List<MarketplaceObservation> observations = await context.FetchAllAsync(results[^1].ResumeCursor);
        Assert.Equal(UsablePrintingCount, observations.Count);
    }

    [Fact]
    public async Task Http_429_pauses_the_connector_after_exactly_one_request()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        context.RecordedResponses.MapStatus(HttpMethod.Get, ScryfallTestContext.ListingPath, System.Net.HttpStatusCode.TooManyRequests);

        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(() => context.PrepareAsync(null));

        Assert.Equal(429, exception.StatusCode);
        Assert.Single(context.RecordedResponses.ReceivedRequests);
        Assert.Empty(context.Server.DownloadRequests);
    }

    [Fact]
    public async Task A_superseded_download_reads_the_listing_again_and_continues_with_the_new_file()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        SnapshotPreparation first = await context.PrepareAsync(null);
        Assert.Equal(ScryfallPreparationPhase.Downloading, ScryfallTestContext.CursorOf(first).Phase);

        const string SecondPath = "/default-cards/default-cards-20261221091002.jsonl.gz";
        context.Server.Remove(ScryfallTestContext.FirstDownloadPath);
        context.Publish("2026-12-21T09:10:02.004+00:00", SecondPath, ScryfallTestContext.Compress(ScryfallTestContext.ExtractBytes));

        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync(first.ResumeCursor);

        Assert.Equal("2026-12-21T09:10:02.004+00:00", ScryfallTestContext.CursorOf(results[^1]).UpdatedAt);
        Assert.Equal(["default-cards-20261221091002.jsonl.gz", "staged-20261221091002.jsonl"], context.FolderContents().Keys);
    }

    [Fact]
    public async Task A_404_while_the_listing_still_names_the_same_file_fails_the_step()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        SnapshotPreparation first = await context.PrepareAsync(null);
        context.Server.Remove(ScryfallTestContext.FirstDownloadPath);

        await Assert.ThrowsAsync<InvalidDataException>(() => context.PrepareAsync(first.ResumeCursor));
    }

    [Fact]
    public async Task A_missing_partial_download_restarts_the_download_from_byte_zero()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create(new Dictionary<string, string?>
        {
            ["Connectors:Scryfall:DownloadChunkKilobytes"] = "1",
        });
        SnapshotPreparation first;
        ScryfallPreparationCursor cursor;
        string? resumeCursor = null;
        do
        {
            first = await context.PrepareAsync(resumeCursor);
            resumeCursor = first.ResumeCursor;
            cursor = ScryfallTestContext.CursorOf(first);
        }
        while (cursor.DownloadedBytes == 0);

        Assert.Equal(ScryfallPreparationPhase.Downloading, cursor.Phase);
        File.Delete(context.PathOf(FirstCompressedName + ".partial"));
        int downloadsBefore = context.Server.DownloadRequests.Count;

        await context.PrepareAsync(first.ResumeCursor);

        Assert.Equal(0L, context.Server.DownloadRequests[downloadsBefore].Headers.Range!.Ranges.Single().From);
    }

    [Fact]
    public async Task A_missing_partial_staged_file_restarts_the_reading_from_the_first_line()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        string? cursor = null;
        ScryfallPreparationCursor reading;
        do
        {
            SnapshotPreparation result = await context.PrepareAsync(cursor);
            cursor = result.ResumeCursor;
            reading = ScryfallTestContext.CursorOf(result);
        }
        while (reading.Phase != ScryfallPreparationPhase.Reading || reading.StagedLines < 2);

        File.Delete(context.PathOf(FirstStagedName + ".partial"));
        SnapshotPreparation next = await context.PrepareAsync(cursor);

        // The reading started again at the first line: the new partial staged file begins with the first usable printing
        // and holds exactly the lines the cursor counts.
        ScryfallPreparationCursor restarted = ScryfallTestContext.CursorOf(next);
        string[] stagedLines = File.ReadAllText(context.PathOf(FirstStagedName + ".partial")).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(ScryfallPreparationPhase.Reading, restarted.Phase);
        Assert.Equal(restarted.StagedLines, stagedLines.Length);
        Assert.Contains("\"Lightning Bolt (m10 146)\"", stagedLines[0], StringComparison.Ordinal);
        List<SnapshotPreparation> results = await context.PrepareUntilReadyAsync(next.ResumeCursor);
        Assert.Equal(UsablePrintingCount, ScryfallTestContext.CursorOf(results[^1]).StagedLines);
    }

    [Fact]
    public async Task A_missing_decompressed_file_restarts_the_decompression_without_downloading()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        string? cursor = null;
        ScryfallPreparationCursor reading;
        do
        {
            SnapshotPreparation result = await context.PrepareAsync(cursor);
            cursor = result.ResumeCursor;
            reading = ScryfallTestContext.CursorOf(result);
        }
        while (reading.Phase != ScryfallPreparationPhase.Reading);

        File.Delete(context.PathOf(FirstDecompressedName));
        int downloadsBefore = context.Server.DownloadRequests.Count;
        SnapshotPreparation next = await context.PrepareAsync(cursor);

        Assert.Equal(downloadsBefore, context.Server.DownloadRequests.Count);
        Assert.Equal(ScryfallPreparationPhase.Decompressing, ScryfallTestContext.CursorOf(next).Phase);
    }

    [Fact]
    public async Task A_decompression_whose_skip_uses_the_whole_step_fails()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        string? cursor = null;
        ScryfallPreparationCursor decompressing;
        do
        {
            SnapshotPreparation result = await context.PrepareAsync(cursor);
            cursor = result.ResumeCursor;
            decompressing = ScryfallTestContext.CursorOf(result);
        }
        while (decompressing.Phase != ScryfallPreparationPhase.Decompressing || decompressing.DecompressedBytes == 0);

        // A deadline that leaves exactly one reading of the clock: the loop's check passes, the check after the skip does not.
        DateTime deadlineUtc = context.TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(4);
        await Assert.ThrowsAsync<TimeoutException>(() => context.Connector.PrepareSnapshotAsync(context.FetchContext(cursor), deadlineUtc, CancellationToken.None));
    }

    [Fact]
    public async Task No_request_is_sent_while_the_connector_is_switched_off()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create(new Dictionary<string, string?>
        {
            ["Connectors:Scryfall:Enabled"] = "false",
        });

        SnapshotPreparation result = await context.PrepareAsync(null);
        List<MarketplaceObservation> observations = await context.FetchAllAsync(null);

        Assert.Equal(SnapshotPreparationStatus.InProgress, result.Status);
        Assert.Null(result.ResumeCursor);
        Assert.Empty(observations);
        Assert.Empty(context.RecordedResponses.ReceivedRequests);
        Assert.Empty(context.Server.DownloadRequests);
        Assert.Empty(context.FolderContents());
    }

    [Fact]
    public async Task Fetch_without_a_staged_file_throws()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => context.FetchAllAsync(null));
    }

    [Fact]
    public async Task Fetch_skips_a_malformed_staged_line_and_reads_the_newest_staged_file()
    {
        using ScryfallTestContext context = ScryfallTestContext.Create();
        Directory.CreateDirectory(context.ConnectorDirectory);
        await File.WriteAllTextAsync(context.PathOf("staged-20261219090000.jsonl"), """{"ExternalItemIdentifier":"old","MarketHashName":"Old (old 1)","LowestPrice":"9.99"}""" + "\n");
        await File.WriteAllTextAsync(
            context.PathOf("staged-20261220090000.jsonl"),
            """{"ExternalItemIdentifier":"a","MarketHashName":"Opt (dmu 60)","LowestPrice":"0.10"}""" + "\nnot json\n"
            + """{"ExternalItemIdentifier":"b","MarketHashName":"Shock (one 144)","LowestPrice":"twelve"}""" + "\n");

        List<MarketplaceObservation> observations = await context.FetchAllAsync(null);

        MarketplaceObservation observation = Assert.Single(observations);
        Assert.Equal("Opt (dmu 60)", observation.MarketHashName);
        Assert.Equal(0.10m, observation.LowestPrice);
    }

    private static async Task<(string? CursorBeforeFailure, Exception Failure)> StepUntilFailureAsync(ScryfallTestContext context)
    {
        string? cursor = null;
        for (int step = 0; step < 1000; step++)
        {
            try
            {
                SnapshotPreparation result = await context.PrepareAsync(cursor);
                cursor = result.ResumeCursor;
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException)
            {
                return (cursor, exception);
            }
        }

        throw new InvalidOperationException("No step failed.");
    }

    private static void AssertGrowing(IEnumerable<long> values)
    {
        List<long> list = [.. values];
        for (int index = 1; index < list.Count; index++)
        {
            Assert.True(list[index] > list[index - 1], $"Position {index} ({list[index]}) does not grow past {list[index - 1]}.");
        }
    }
}
