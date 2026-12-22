using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Common;
using SharpCompress.Readers;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>
/// Downloads the 7-Zip file of a day into the connector folder, reads the prices of the wanted card games from it and deletes it. The
/// files inside are <c>&lt;date&gt;/&lt;category&gt;/&lt;set&gt;/prices</c>.
/// </summary>
public sealed class TcgCsvArchiveClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<TcgCsvArchiveOptions> options,
    IConnectorDataDirectory connectorDataDirectory) : ITcgCsvArchiveClient
{
    /// <summary>A client of its own: when the source refuses its archive, the connectors with the daily prices are not paused.</summary>
    internal const string HttpClientName = "TcgCsvArchive";

    private const string PricesFileName = "prices";
    private const long BytesPerMegabyte = 1024 * 1024;

    public async Task<ILookup<int, TcgCsvPrice>?> GetPricesAsync(DateOnly day, IReadOnlyCollection<int> categories, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(categories);

        TcgCsvArchiveOptions settings = options.CurrentValue;
        string date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string path = Path.Combine(connectorDataDirectory.GetDirectory(HttpClientName), "archive-" + date + ".7z.partial");
        try
        {
            return await DownloadAsync(settings, date, path, cancellationToken)
                ? await ReadAsync(path, date, categories, cancellationToken)
                : null;
        }
        catch (Exception exception) when (exception is SharpCompressException or IndexOutOfRangeException or NullReferenceException or ArgumentException or InvalidOperationException or JsonException or EndOfStreamException)
        {
            // The library reports a cut-off file in all of these ways.
            throw new InvalidDataException($"The price archive of {date} cannot be read.", exception);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private async Task<bool> DownloadAsync(TcgCsvArchiveOptions settings, string date, string path, CancellationToken cancellationToken)
    {
        using HttpClient client = httpClientFactory.CreateClient(HttpClientName);
        Uri uri = new(settings.Path.Replace("{0}", date, StringComparison.Ordinal), UriKind.Relative);
        using HttpResponseMessage response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > settings.MaximumMegabytes * BytesPerMegabyte)
        {
            throw new InvalidDataException($"The price archive of {date} is larger than {settings.MaximumMegabytes} MB.");
        }

        await using FileStream file = File.Create(path);
        await response.Content.CopyToAsync(file, cancellationToken);
        return true;
    }

    private static async Task<ILookup<int, TcgCsvPrice>> ReadAsync(string path, string date, IReadOnlyCollection<int> categories, CancellationToken cancellationToken)
    {
        Dictionary<string, int> folders = categories.Distinct().ToDictionary(category => string.Create(CultureInfo.InvariantCulture, $"{date}/{category}/"), StringComparer.Ordinal);
        List<(int Category, TcgCsvPrice Price)> prices = [];
        await using FileStream file = File.OpenRead(path);
        using SevenZipArchive archive = SevenZipArchive.Open(file);

        // The files are packed as one block, so they are read in order and never one by one.
        using IReader reader = archive.ExtractAllEntries();
        while (reader.MoveToNextEntry())
        {
            string name = reader.Entry.Key?.Replace('\\', '/') ?? string.Empty;
            string? folder = folders.Keys.FirstOrDefault(folder => name.StartsWith(folder, StringComparison.Ordinal));
            if (folder is null || reader.Entry.IsDirectory || !name.EndsWith("/" + PricesFileName, StringComparison.Ordinal))
            {
                continue;
            }

            await using Stream body = reader.OpenEntryStream();
            prices.AddRange((await TcgCsvResponseParser.ParsePricesAsync(body, cancellationToken)).Select(price => (folders[folder], price)));
        }

        return prices.ToLookup(entry => entry.Category, entry => entry.Price);
    }
}
