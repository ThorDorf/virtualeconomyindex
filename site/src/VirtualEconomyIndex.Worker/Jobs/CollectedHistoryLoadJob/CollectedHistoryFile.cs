using System.Globalization;
using System.IO.Compression;
using System.Text;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

/// <summary>
/// Reads one file of collected history: gzip of UTF-8 lines with tab-separated fields. The first line names the format, the game, the
/// marketplace whose item identifiers the lines use (empty when they are market hash names), the source, the price kind and the
/// currency. Every other line is one item: its key, its first day, and one value per day from then on, separated by commas. A value is
/// <c>price</c> or <c>price:volume</c>, and empty for a day without a price. The best-known items come first.
/// </summary>
internal sealed class CollectedHistoryFile : IDisposable
{
    public const string SearchPattern = "*.txt.gz";

    internal const string FormatName = "collected-history-1";

    private const char FieldSeparator = '\t';
    private const char DaySeparator = ',';
    private const char VolumeSeparator = ':';
    private const string DayFormat = "yyyy-MM-dd";

    private readonly StreamReader reader;

    private CollectedHistoryFile(StreamReader reader, CollectedHistoryHeader header)
    {
        this.reader = reader;
        Header = header;
    }

    public CollectedHistoryHeader Header { get; }

    public static async Task<CollectedHistoryFile> OpenAsync(string path, CancellationToken cancellationToken)
    {
        var reader = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress), Encoding.UTF8);
        try
        {
            var fields = (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) ?? string.Empty).Split(FieldSeparator);
            if (fields.Length != 6 || fields[0] != FormatName)
            {
                throw new InvalidDataException($"The first line of {Path.GetFileName(path)} is not that of a {FormatName} file.");
            }

            return new CollectedHistoryFile(reader, new CollectedHistoryHeader(fields[1], fields[2].Length == 0 ? null : fields[2], fields[3], Enum.Parse<SourcePriceKind>(fields[4]), fields[5]));
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    /// <summary>Passes the items an earlier step has loaded.</summary>
    public async Task SkipAsync(int itemCount, CancellationToken cancellationToken)
    {
        for (var index = 0; index < itemCount && await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is not null; index++)
        {
        }
    }

    /// <summary>The next items, fewer than <paramref name="itemCount"/> only at the end of the file.</summary>
    public async Task<IReadOnlyList<CollectedSeries>> ReadAsync(int itemCount, CancellationToken cancellationToken)
    {
        var items = new List<CollectedSeries>(itemCount);
        while (items.Count < itemCount && await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            items.Add(Parse(line));
        }

        return items;
    }

    public void Dispose() => reader.Dispose();

    internal static CollectedSeries Parse(string line)
    {
        var fields = line.Split(FieldSeparator);
        if (fields.Length != 3)
        {
            throw new InvalidDataException($"A line has {fields.Length} fields instead of 3.");
        }

        var day = DateOnly.ParseExact(fields[1], DayFormat, CultureInfo.InvariantCulture);
        var points = new List<CollectedPoint>();
        foreach (var value in fields[2].Split(DaySeparator))
        {
            if (value.Length > 0)
            {
                var parts = value.Split(VolumeSeparator, 2);
                points.Add(new CollectedPoint(
                    day,
                    decimal.Parse(parts[0], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture),
                    parts.Length == 2 ? int.Parse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture) : null));
            }

            day = day.AddDays(1);
        }

        return new CollectedSeries(fields[0], points);
    }
}

/// <summary>What all items of a file have in common. <paramref name="MarketplaceSlug"/> is null when the keys are market hash names.</summary>
internal sealed record CollectedHistoryHeader(string GameSlug, string? MarketplaceSlug, string SourceName, SourcePriceKind PriceKind, string CurrencyCode);

/// <summary>One item of a file with its days, oldest first.</summary>
internal sealed record CollectedSeries(string Key, IReadOnlyList<CollectedPoint> Points);

internal readonly record struct CollectedPoint(DateOnly Day, decimal Price, int? Volume);
