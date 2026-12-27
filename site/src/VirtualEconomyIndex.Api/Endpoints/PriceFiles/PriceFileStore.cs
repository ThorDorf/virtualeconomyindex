using System.Globalization;
using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Api.Endpoints.PriceFiles;

/// <summary>
/// The finished answers of <c>/games/{game}/prices</c>, compressed on disk, so that a request costs no database call and hardly any memory.
/// Every file has a name of its own: on Windows a file that is being sent cannot be replaced.
/// </summary>
public sealed class PriceFileStore(IOptions<PriceFileOptions> options, ApiAnswers answers, IHostEnvironment environment, TimeProvider timeProvider)
{
    private const string Extension = ".json.gz";
    private const string UnfinishedExtension = ".unfinished";
    private const string TimeFormat = "yyyyMMdd'T'HHmmss'Z'";

    /// <summary>The newest file, and the one a request may have picked just before that was there.</summary>
    private const int KeptFiles = 2;

    /// <summary>Steam's names hold ★ and ™, which stay readable.</summary>
    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly JsonSerializerOptions Json = new(ApiAnswers.Json) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The newest file of a game that is not too old, or null.</summary>
    public PriceFile? Find(string gameSlug)
    {
        var directory = GameDirectory(gameSlug);
        if (!Directory.Exists(directory) || Files(directory).FirstOrDefault() is not { } path
            || !DateTime.TryParseExact(
                Path.GetFileName(path)[..^Extension.Length],
                TimeFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var madeAtUtc))
        {
            return null;
        }

        return timeProvider.GetUtcNow().UtcDateTime - madeAtUtc <= TimeSpan.FromHours(options.Value.MaximumAgeHours) ? new PriceFile(path, madeAtUtc) : null;
    }

    /// <summary>Writes a new file from <paramref name="prices"/> and returns how many it holds. Without a price the last file stays.</summary>
    public async Task<int> WriteAsync(string gameSlug, IAsyncEnumerable<IReadOnlyList<NamedPriceReadModel>> prices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prices);
        var directory = GameDirectory(gameSlug);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, timeProvider.GetUtcNow().UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture) + Extension);
        var unfinishedPath = path + UnfinishedExtension;
        var count = 0;
        try
        {
            await using (var file = new FileStream(unfinishedPath, FileMode.Create, FileAccess.Write, FileShare.None))
            await using (var compressed = new GZipStream(file, CompressionLevel.Optimal))
            await using (var writer = new Utf8JsonWriter(compressed, WriterOptions))
            {
                writer.WriteStartObject();
                writer.WriteStartObject("data");
                await foreach (var part in prices.WithCancellation(cancellationToken))
                {
                    foreach (var price in part)
                    {
                        writer.WritePropertyName(price.MarketHashName);
                        JsonSerializer.Serialize(writer, new NamedPriceAnswer(price.Price, price.CalculatedAtUtc, price.MarketplaceCount), Json);
                    }

                    count += part.Count;
                    await writer.FlushAsync(cancellationToken);
                }

                writer.WriteEndObject();
                writer.WritePropertyName("meta");
                JsonSerializer.Serialize(writer, answers.FileMeta(count), Json);
                writer.WriteEndObject();
            }

            if (count > 0)
            {
                File.Move(unfinishedPath, path, overwrite: true);
            }
        }
        finally
        {
            File.Delete(unfinishedPath);
        }

        foreach (var old in Files(directory).Skip(KeptFiles))
        {
            try
            {
                File.Delete(old);
            }
            catch (IOException)
            {
                // Still being sent; the next run deletes it.
            }
        }

        return count;
    }

    private string GameDirectory(string gameSlug) => Path.Combine(Path.GetFullPath(options.Value.Directory, environment.ContentRootPath), gameSlug);

    /// <summary>The finished files, the newest first: their names are their times.</summary>
    private static IEnumerable<string> Files(string directory) => Directory
        .EnumerateFiles(directory)
        .Where(path => path.EndsWith(Extension, StringComparison.Ordinal))
        .OrderByDescending(path => path, StringComparer.Ordinal);
}
