using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>
/// The TCGplayer market prices of one card game as TCGCSV publishes them once a day (EXP-038, EXP-052): two keyless requests per
/// set, prepared over several steps into one file (decision DATA-9), and read again only when the source has a newer build. Every
/// poll in between repeats the prices of that file. The kill switch is <c>Connectors:&lt;ConnectorName&gt;:Enabled</c>.
/// </summary>
public abstract partial class TcgCsvCardConnector(
    string connectorName,
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<TcgCsvOptions> tcgCsvOptions,
    Lazy<TcgCsvSnapshot> snapshot,
    TimeProvider timeProvider,
    ILogger logger) : ISnapshotPreparingConnector
{
    private const string CurrencyCode = "USD";
    private const int MaximumBuildLength = 100;

    public string ConnectorName => connectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async Task<SnapshotPreparation> PrepareSnapshotAsync(ConnectorFetchContext context, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            return new SnapshotPreparation(SnapshotPreparationStatus.InProgress, context.ResumeCursor, 0, null, "the connector is switched off");
        }

        TcgCsvOptions options = tcgCsvOptions.Get(ConnectorName);
        TcgCsvSnapshot files = snapshot.Value;
        DateTime stopAtUtc = deadlineUtc.AddSeconds(-options.StepSafetySeconds);
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);

        TcgCsvCursor? cursor = TcgCsvCursor.TryParse(context.ResumeCursor);
        if (cursor is null || cursor.IsComplete || !CanContinue(files, cursor))
        {
            string build = await ReadBuildAsync(client, options, timeProvider.GetUtcNow(), cancellationToken);
            if (cursor is { IsComplete: true } && cursor.Build == build && files.Exists)
            {
                return CreateResult(SnapshotPreparationStatus.Ready, cursor, $"unchanged since {build}");
            }

            cursor = await StartAsync(client, options, files, build, cancellationToken);
        }

        TcgCsvCursor start = cursor;
        List<TcgCsvSet> sets = JsonSerializer.Deserialize<List<TcgCsvSet>>(await File.ReadAllTextAsync(files.SetsPath, cancellationToken)) ?? [];
        await using (FileStream output = new(files.PartialPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
        {
            output.SetLength(cursor.WrittenBytes);
            output.Seek(0, SeekOrigin.End);
            while (!cursor.IsComplete && timeProvider.GetUtcNow().UtcDateTime < stopAtUtc)
            {
                TcgCsvSet set = sets[cursor.NextSet];
                IReadOnlyList<TcgCsvCard> cards;
                bool isPassed = false;
                try
                {
                    cards = await ReadCardsAsync(client, options, set, cancellationToken);
                }
                catch (ConnectorPausedException) when (cursor != start)
                {
                    // The sets read so far are kept; the next step meets the pause itself.
                    break;
                }
                catch (Exception exception) when (exception is HttpRequestException or JsonException or ExecutionRejectedException)
                {
                    LogSetFailed(logger, exception, ConnectorName, set.Name);
                    if (cursor.FailedAttempts + 1 < options.MaximumAttemptsPerSet)
                    {
                        cursor = cursor with { FailedAttempts = cursor.FailedAttempts + 1 };
                        break;
                    }

                    if (cursor.PassedSets >= options.MaximumPassedSets)
                    {
                        throw new InvalidDataException("Too many sets of the source have no usable answer; the previous snapshot stays.", exception);
                    }

                    isPassed = true;
                    cards = await ReadFormerCardsAsync(files, set, cancellationToken);
                }

                foreach (TcgCsvCard card in cards)
                {
                    await output.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(card) + "\n"), cancellationToken);
                }

                await output.FlushAsync(cancellationToken);
                cursor = cursor with { NextSet = cursor.NextSet + 1, WrittenBytes = output.Length, FailedAttempts = 0, PassedSets = cursor.PassedSets + (isPassed ? 1 : 0) };
            }
        }

        if (!cursor.IsComplete)
        {
            return CreateResult(SnapshotPreparationStatus.InProgress, cursor, string.Create(CultureInfo.InvariantCulture, $"{cursor.NextSet} of {cursor.SetCount} sets read"));
        }

        if (cursor.WrittenBytes == 0)
        {
            throw new InvalidDataException("No set of the source has a card with a price; the previous snapshot stays.");
        }

        File.Move(files.PartialPath, files.SnapshotPath, overwrite: true);
        File.Delete(files.SetsPath);
        return CreateResult(SnapshotPreparationStatus.Ready, cursor, string.Create(CultureInfo.InvariantCulture, $"{cursor.SetCount} sets read, build {cursor.Build}"));
    }

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            yield break;
        }

        string productUrlTemplate = tcgCsvOptions.Get(ConnectorName).ProductUrlTemplate;
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        int priceCount = 0;
        await foreach (TcgCsvCard card in snapshot.Value.ReadCardsAsync(cancellationToken))
        {
            foreach (TcgCsvPrice price in card.Prices)
            {
                priceCount++;
                yield return new MarketplaceObservation(

                    // Cards are matched by identifier; this name only appears in logs.
                    MarketHashName: $"{card.Name} {card.Number} {card.SetName} ({price.Finish})",
                    ExternalItemIdentifier: price.ExternalItemIdentifier,
                    LowestPrice: price.MarketPrice,
                    CurrencyCode: CurrencyCode,
                    Quantity: null,
                    MedianPrice: null,
                    HighestBuyOrderPrice: null,
                    SalesCountLast24Hours: null,
                    ListingUrl: productUrlTemplate.Replace("{0}", card.ProductIdentifier.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal),
                    ObservedAtUtc: observedAtUtc,
                    NextResumeCursor: null);
            }
        }

        LogPollRead(logger, ConnectorName, priceCount);
    }

    internal static string FormatSetPath(string template, int category, int set) => template
        .Replace("{0}", category.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
        .Replace("{1}", set.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    private static bool CanContinue(TcgCsvSnapshot files, TcgCsvCursor cursor) =>
        File.Exists(files.SetsPath) && File.Exists(files.PartialPath) && new FileInfo(files.PartialPath).Length >= cursor.WrittenBytes;

    private static SnapshotPreparation CreateResult(SnapshotPreparationStatus status, TcgCsvCursor cursor, string summary) =>
        new(status, cursor.Serialize(), cursor.NextSet, cursor.SetCount, summary);

    /// <summary>Reads the list of sets and starts an empty snapshot. Sets that are not out yet have no settled prices.</summary>
    private async Task<TcgCsvCursor> StartAsync(HttpClient client, TcgCsvOptions options, TcgCsvSnapshot files, string build, CancellationToken cancellationToken)
    {
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        await using Stream body = await GetAsync(client, FormatSetPath(options.SetsPath, options.CategoryIdentifier, 0), cancellationToken);
        List<TcgCsvSet> sets = [.. (await TcgCsvResponseParser.ParseSetsAsync(body, cancellationToken))
            .Where(set => set.PublishedOn <= today && (!options.ExcludedSets.Contains(set.Name) || (options.IncludeSealedProducts && options.SealedProductSets.Contains(set.Name))))];
        if (sets.Count == 0)
        {
            throw new InvalidDataException("The source lists no sets.");
        }

        await File.WriteAllTextAsync(files.SetsPath, JsonSerializer.Serialize(sets), cancellationToken);
        await File.WriteAllBytesAsync(files.PartialPath, [], cancellationToken);
        LogPreparationStarted(logger, ConnectorName, build, sets.Count);
        return new TcgCsvCursor(build, 0, sets.Count, 0);
    }

    private static async Task<IReadOnlyList<TcgCsvCard>> ReadCardsAsync(HttpClient client, TcgCsvOptions options, TcgCsvSet set, CancellationToken cancellationToken)
    {
        await using Stream pricesBody = await GetAsync(client, FormatSetPath(options.PricesPath, options.CategoryIdentifier, set.Identifier), cancellationToken);
        ILookup<int, TcgCsvPrice> prices = (await TcgCsvResponseParser.ParsePricesAsync(pricesBody, options.MaximumOfferToMarketPriceRatio, cancellationToken)).ToLookup(price => price.ProductIdentifier);
        if (prices.Count == 0)
        {
            return [];
        }

        await using Stream productsBody = await GetAsync(client, FormatSetPath(options.ProductsPath, options.CategoryIdentifier, set.Identifier), cancellationToken);
        return await TcgCsvResponseParser.ParseCardsAsync(productsBody, set, prices, options, cancellationToken);
    }

    private static async Task<List<TcgCsvCard>> ReadFormerCardsAsync(TcgCsvSnapshot files, TcgCsvSet set, CancellationToken cancellationToken)
    {
        List<TcgCsvCard> cards = [];
        if (files.Exists)
        {
            await foreach (TcgCsvCard card in files.ReadCardsAsync(cancellationToken))
            {
                if (card.SetIdentifier == set.Identifier)
                {
                    cards.Add(card);
                }
            }
        }

        return cards;
    }

    private static async Task<string> ReadBuildAsync(HttpClient client, TcgCsvOptions options, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(new Uri(options.LastUpdatedPath, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        string build = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
        if (build.Length is 0 or > MaximumBuildLength)
        {
            throw new InvalidDataException("The source names no time of its newest build.");
        }

        return DateTimeOffset.TryParse(build, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset builtAt) && now - builtAt > TimeSpan.FromDays(options.MaximumBuildAgeDays)
            ? throw new InvalidDataException($"The source has no build newer than {build}.")
            : build;
    }

    private static async Task<Stream> GetAsync(HttpClient client, string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        return new MemoryStream(await response.Content.ReadAsByteArrayAsync(cancellationToken), writable: false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{ConnectorName} build {Build}: reading {SetCount} sets")]
    private static partial void LogPreparationStarted(ILogger logger, string connectorName, string build, int setCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ConnectorName}: the set {SetName} has no usable answer")]
    private static partial void LogSetFailed(ILogger logger, Exception exception, string connectorName, string setName);

    [LoggerMessage(Level = LogLevel.Information, Message = "{ConnectorName} poll read {PriceCount} prices from the snapshot")]
    private static partial void LogPollRead(ILogger logger, string connectorName, int priceCount);
}
