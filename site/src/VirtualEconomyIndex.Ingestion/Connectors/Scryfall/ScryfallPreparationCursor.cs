using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>
/// Every position of a Scryfall snapshot preparation, kept in <c>connector_health.resume_cursor</c> as JSON (task EXP-042
/// step 3). It names one bulk file by its <see cref="UpdatedAt"/>, whose stamp names the files of the preparation.
/// </summary>
/// <param name="UpdatedAt">The <c>updated_at</c> of the <c>default_cards</c> entry, as listed.</param>
/// <param name="DownloadUri">The <c>jsonl_download_uri</c> of the entry.</param>
/// <param name="CompressedSize">The <c>compressed_size</c> of the entry, in bytes.</param>
/// <param name="Phase">The phase the next call continues.</param>
/// <param name="DownloadedBytes">Length of the partial download.</param>
/// <param name="DecompressedBytes">Length of the partial decompressed file, or of the complete one from phase <c>Reading</c> on.</param>
/// <param name="ReadBytes">Byte position in the decompressed file of the next line to read.</param>
/// <param name="StagedBytes">Length of the partial staged file.</param>
/// <param name="StagedLines">Lines in the staged file.</param>
public sealed record ScryfallPreparationCursor(
    string UpdatedAt,
    string DownloadUri,
    long CompressedSize,
    ScryfallPreparationPhase Phase,
    long DownloadedBytes,
    long DecompressedBytes,
    long ReadBytes,
    long StagedBytes,
    long StagedLines)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// The stamp of the file names: <see cref="UpdatedAt"/> in Coordinated Universal Time, written <c>yyyyMMddHHmmss</c>,
    /// because an ISO 8601 time contains <c>:</c>, which Windows does not allow in a file name.
    /// </summary>
    [JsonIgnore]
    public string Stamp => StampOf(UpdatedAt);

    /// <summary>A new cursor at the start of the download of one listed file.</summary>
    public static ScryfallPreparationCursor StartDownload(string updatedAt, string downloadUri, long compressedSize) =>
        new(updatedAt, downloadUri, compressedSize, ScryfallPreparationPhase.Downloading, 0, 0, 0, 0, 0);

    /// <summary>The stamp of an <c>updated_at</c> value; throws <see cref="FormatException"/> when it is not a time.</summary>
    public static string StampOf(string updatedAt)
    {
        DateTimeOffset time = DateTimeOffset.Parse(updatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        return time.UtcDateTime.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads a stored cursor; null when there is none or it cannot be read (then the preparation starts again from the
    /// listing).
    /// </summary>
    public static ScryfallPreparationCursor? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            ScryfallPreparationCursor? cursor = JsonSerializer.Deserialize<ScryfallPreparationCursor>(text, SerializerOptions);
            if (cursor is null || string.IsNullOrEmpty(cursor.UpdatedAt) || string.IsNullOrEmpty(cursor.DownloadUri))
            {
                return null;
            }

            _ = cursor.Stamp;
            return cursor;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>The cursor as compact JSON.</summary>
    public string Serialize() => JsonSerializer.Serialize(this, SerializerOptions);
}
