using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>
/// Downloads the ByMykel CSGO-API files (data sources section 2.1), validates them and keeps the last good copy on disk.
/// A failed or invalid download returns the last good copy, so the catalogue import never depends on GitHub being reachable.
/// </summary>
public sealed partial class ByMykelCatalogueClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<ByMykelCatalogueOptions> catalogueOptions,
    IHostEnvironment hostEnvironment,
    TimeProvider timeProvider,
    ILogger<ByMykelCatalogueClient> logger) : ICounterStrike2CatalogueSource, IDisposable
{
    public const string ConnectorName = "ByMykelCatalogue";

    private const int MaximumLoggedProblems = 10;

    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<CounterStrike2CatalogueSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            ByMykelCatalogueOptions options = catalogueOptions.CurrentValue;
            ByMykelCatalogueLastGoodCopy lastGoodCopy = new(ResolveDirectory(options.LastGoodCopyDirectory));

            if (!connectorOptions.Get(ConnectorName).Enabled)
            {
                LogDisabled(ConnectorName);
                return LoadLastGoodCopy(lastGoodCopy);
            }

            CounterStrike2CatalogueSnapshot? downloaded = await TryDownloadAsync(options, lastGoodCopy, cancellationToken);
            return downloaded ?? LoadLastGoodCopy(lastGoodCopy);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();

    private async Task<CounterStrike2CatalogueSnapshot?> TryDownloadAsync(
        ByMykelCatalogueOptions options,
        ByMykelCatalogueLastGoodCopy lastGoodCopy,
        CancellationToken cancellationToken)
    {
        try
        {
            Dictionary<string, byte[]> files = await DownloadFilesAsync(options, cancellationToken);
            ParsedCatalogue parsed = ByMykelCatalogueParser.Parse(files);

            IReadOnlyList<string> problems = ByMykelCatalogueParser.Validate(
                parsed,
                lastGoodCopy.ReadManifest()?.RecordCounts,
                options.MaximumShrinkPercent);
            if (problems.Count > 0)
            {
                LogInvalidDownload(string.Join(" ", problems.Take(MaximumLoggedProblems)));
                return null;
            }

            string contentHash = ByMykelCatalogueParser.ComputeContentHash(files);
            DateTime retrievedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            if (lastGoodCopy.ReadManifest()?.ContentHash != contentHash)
            {
                lastGoodCopy.Write(files, new LastGoodCopyManifest(contentHash, retrievedAtUtc, parsed.RecordCounts));
            }

            CounterStrike2CatalogueSnapshot snapshot = ToSnapshot(parsed, contentHash, retrievedAtUtc, isLastGoodCopy: false);
            LogDownloaded(snapshot.Skins.Count, snapshot.Variants.Count, snapshot.Containers.Count, snapshot.Collections.Count, snapshot.SimpleItems.Count);
            return snapshot;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogDownloadFailed(exception);
            return null;
        }
    }

    private async Task<Dictionary<string, byte[]>> DownloadFilesAsync(ByMykelCatalogueOptions options, CancellationToken cancellationToken)
    {
        Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        foreach (string fileName in ByMykelCatalogueFiles.All)
        {
            Uri address = new($"{options.GitReference.Trim('/')}/{options.ApiPath.Trim('/')}/{fileName}", UriKind.Relative);
            using HttpResponseMessage response = await client.GetAsync(address, cancellationToken);
            response.EnsureSuccessStatusCode();
            files[fileName] = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }

        return files;
    }

    private CounterStrike2CatalogueSnapshot LoadLastGoodCopy(ByMykelCatalogueLastGoodCopy lastGoodCopy)
    {
        (LastGoodCopyManifest Manifest, Dictionary<string, byte[]> Files)? copy = lastGoodCopy.ReadFiles();
        if (copy is null)
        {
            throw new CatalogueUnavailableException("The catalogue could not be downloaded and there is no valid last good copy.");
        }

        try
        {
            ParsedCatalogue parsed = ByMykelCatalogueParser.Parse(copy.Value.Files);
            return ToSnapshot(parsed, copy.Value.Manifest.ContentHash, copy.Value.Manifest.RetrievedAtUtc, isLastGoodCopy: true);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            throw new CatalogueUnavailableException("The last good copy of the catalogue cannot be read.", exception);
        }
    }

    /// <summary>Builds the snapshot with one variant per market hash name (decision DATA-8) and logs the merge once.</summary>
    private CounterStrike2CatalogueSnapshot ToSnapshot(ParsedCatalogue parsed, string contentHash, DateTime retrievedAtUtc, bool isLastGoodCopy)
    {
        MarketHashNameMerge merge = ByMykelCatalogueParser.MergeDuplicateMarketHashNames(parsed);
        LogMergedDuplicates(merge.NamesWithDuplicates, merge.RecordsDropped);
        ParsedCatalogue merged = merge.Catalogue;
        return new CounterStrike2CatalogueSnapshot(
            merged.Skins, merged.Variants, merged.Containers, merged.Collections, merged.SimpleItems, contentHash, retrievedAtUtc, isLastGoodCopy);
    }

    private string ResolveDirectory(string directory) =>
        Path.IsPathRooted(directory) ? directory : Path.Combine(hostEnvironment.ContentRootPath, directory);

    [LoggerMessage(Level = LogLevel.Information, Message = "The {ConnectorName} source is disabled; using the last good copy.")]
    private partial void LogDisabled(string connectorName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Merged records that share a market hash name: {NameCount} names had duplicates and {DroppedRecordCount} records were dropped.")]
    private partial void LogMergedDuplicates(int nameCount, int droppedRecordCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "The downloaded catalogue is invalid and is ignored: {Problems}")]
    private partial void LogInvalidDownload(string problems);

    [LoggerMessage(Level = LogLevel.Information, Message = "Downloaded the catalogue: {SkinCount} skins, {VariantCount} variants, {ContainerCount} containers, {CollectionCount} collections, {SimpleItemCount} other items.")]
    private partial void LogDownloaded(int skinCount, int variantCount, int containerCount, int collectionCount, int simpleItemCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "Downloading the catalogue failed; the last good copy is used.")]
    private partial void LogDownloadFailed(Exception exception);
}
