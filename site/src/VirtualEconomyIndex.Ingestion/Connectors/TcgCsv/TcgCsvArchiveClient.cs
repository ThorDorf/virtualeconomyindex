using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Common;
using SharpCompress.Compressors.PPMd;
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
    private const int SignatureLength = 32;

    public async Task<ILookup<int, TcgCsvPrice>?> GetPricesAsync(DateOnly day, IReadOnlyCollection<int> categories, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(categories);

        TcgCsvArchiveOptions settings = options.CurrentValue;
        string date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string path = Path.Combine(connectorDataDirectory.GetDirectory(HttpClientName), "archive-" + date + ".7z.partial");
        try
        {
            return await DownloadAsync(settings, date, path, cancellationToken)
                ? await ReadAsync(path, date, categories, settings, cancellationToken)
                : null;
        }
        catch (Exception exception) when (exception is SharpCompressException or IndexOutOfRangeException or NullReferenceException or ArgumentException or InvalidOperationException or JsonException or EndOfStreamException or OverflowException)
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

    /// <summary>
    /// The source writes seven bytes of PPMd settings where 7-Zip writes five, and SharpCompress then picks another PPMd variant
    /// and fails. So the library only reads the list of files; the packed data, one block after the signature, is unpacked here.
    /// </summary>
    private static async Task<ILookup<int, TcgCsvPrice>> ReadAsync(string path, string date, IReadOnlyCollection<int> categories, TcgCsvArchiveOptions settings, CancellationToken cancellationToken)
    {
        Dictionary<string, int> folders = categories.Distinct().ToDictionary(category => string.Create(CultureInfo.InvariantCulture, $"{date}/{category}/"), StringComparer.Ordinal);
        List<(string Name, int Size)> entries;
        await using (FileStream file = File.OpenRead(path))
        {
            using SevenZipArchive archive = SevenZipArchive.Open(file);
            entries = [.. archive.Entries
                .Where(entry => !entry.IsDirectory && entry.Size > 0)
                .Select(entry => (entry.Key?.Replace('\\', '/') ?? string.Empty, checked((int)entry.Size)))];
        }

        int remaining = entries.Count(entry => FindFolder(entry.Name) is not null);
        byte[] modelSettings = new byte[1 + sizeof(int)];
        modelSettings[0] = (byte)settings.ModelOrder;
        BinaryPrimitives.WriteInt32LittleEndian(modelSettings.AsSpan(1), settings.ModelMegabytes * (int)BytesPerMegabyte);

        await using FileStream packed = File.OpenRead(path);
        packed.Position = SignatureLength;
        await using PpmdStream unpacked = new(new PpmdProperties(modelSettings), packed, compress: false);
        List<(int Category, TcgCsvPrice Price)> prices = [];
        byte[] buffer = [];
        foreach ((string Name, int Size) entry in entries)
        {
            if (remaining == 0)
            {
                break;
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (buffer.Length < entry.Size)
            {
                buffer = new byte[entry.Size * 2];
            }

            unpacked.ReadExactly(buffer, 0, entry.Size);
            if (FindFolder(entry.Name) is { } folder)
            {
                remaining--;
                prices.AddRange((await TcgCsvResponseParser.ParsePricesAsync(new MemoryStream(buffer, 0, entry.Size, writable: false), settings.MaximumOfferToMarketPriceRatio, cancellationToken)).Select(price => (folders[folder], price)));
            }
        }

        return prices.ToLookup(entry => entry.Category, entry => entry.Price);

        string? FindFolder(string name) => name.EndsWith("/" + PricesFileName, StringComparison.Ordinal)
            ? folders.Keys.FirstOrDefault(folder => name.StartsWith(folder, StringComparison.Ordinal))
            : null;
    }
}
