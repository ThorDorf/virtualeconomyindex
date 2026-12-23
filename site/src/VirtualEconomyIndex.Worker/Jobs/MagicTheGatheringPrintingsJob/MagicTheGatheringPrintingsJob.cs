using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;

/// <summary>
/// Reads the prices of every printing of the followed Magic cards from each new bulk file the Scryfall connector prepared, so that a
/// card page can show what the same card costs in other sets. It asks the source for nothing.
/// </summary>
public sealed class MagicTheGatheringPrintingsJob(
    IConnectorDataDirectory connectorDataDirectory,
    PilotCardListStore pilotCardListStore,
    MagicTheGatheringPrintingStore store,
    IOptions<MagicTheGatheringPrintingsOptions> options,
    IOptions<MagicTheGatheringCatalogueImportJobOptions> catalogueOptions,
    TimeProvider timeProvider) : IBackgroundJob
{
    private const string OracleIdentifierProperty = "\"oracle_id\":\"";

    public string Name => nameof(MagicTheGatheringPrintingsJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var bulkFilePath = ScryfallBulkFile.FindPrepared(connectorDataDirectory.GetDirectory(ScryfallConnector.StaticConnectorName));
        var cards = await pilotCardListStore.ReadAsync(cancellationToken).ConfigureAwait(false);
        if (bulkFilePath is null || cards is null)
        {
            return JobStepResult.Completed(0, 0, "no prepared Scryfall file or no cards yet");
        }

        var fileName = Path.GetFileName(bulkFilePath);
        var source = SourceOf(fileName, cards);
        if ((await store.ReadAsync(cancellationToken).ConfigureAwait(false))?.Source == source)
        {
            return JobStepResult.Completed(0, 0, "nothing new");
        }

        var printings = cards.ToDictionary(card => card.OracleIdentifier, _ => new List<ScryfallCard>(), StringComparer.Ordinal);
        await using (var file = File.OpenRead(bulkFilePath))
        await using (var decompressed = new GZipStream(file, CompressionMode.Decompress))
        using (var reader = new StreamReader(decompressed, Encoding.UTF8))
        {
            while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                if (timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
                {
                    throw new TimeoutException($"'{fileName}' was not read completely before the end of the step.");
                }

                // Most lines belong to other cards; only the followed ones are worth parsing.
                if (OracleIdentifierOf(line) is { } identifier && printings.TryGetValue(identifier, out var ofCard))
                {
                    var card = ScryfallCardLineParser.Parse(line);
                    if (IsPricedPaperPrinting(card))
                    {
                        ofCard.Add(card);
                    }
                }
            }
        }

        await store.WriteAsync(
            new MagicTheGatheringPrintingPrices(source, cards
                .Where(card => printings[card.OracleIdentifier].Count > 0)
                .ToDictionary(card => card.OracleIdentifier, card => Summarise(printings[card.OracleIdentifier], card.ScryfallIdentifier), StringComparer.Ordinal)),
            cancellationToken).ConfigureAwait(false);
        var count = printings.Values.Sum(ofCard => ofCard.Count);
        return JobStepResult.Completed(count, 0, string.Create(CultureInfo.InvariantCulture, $"{count} printings of {cards.Count} cards"));
    }

    /// <summary>
    /// Of a long row, the cheapest first: both ends, and between them the prices nearest to equal steps of the ratio, so that the row climbs
    /// evenly although most printings cost about the same. The printing at <paramref name="alwaysKept"/>, unless negative, takes the place of
    /// the one between the ends that is nearest to it in price.
    /// </summary>
    internal static IReadOnlyList<int> Spread(IReadOnlyList<decimal> sortedPrices, int maximumCount, int alwaysKept = -1)
    {
        if (sortedPrices.Count <= maximumCount)
        {
            return [.. Enumerable.Range(0, sortedPrices.Count)];
        }

        var lowest = Math.Log((double)sortedPrices[0]);
        var step = (Math.Log((double)sortedPrices[^1]) - lowest) / (maximumCount - 1);
        var places = new List<int> { 0 };
        for (var place = 1; place < maximumCount - 1; place++)
        {
            var wanted = lowest + (step * place);
            var first = places[^1] + 1;
            var last = sortedPrices.Count - (maximumCount - place);
            places.Add(Enumerable.Range(first, last - first + 1).MinBy(index => Math.Abs(Math.Log((double)sortedPrices[index]) - wanted)));
        }

        places.Add(sortedPrices.Count - 1);
        if (alwaysKept < 0 || places.Contains(alwaysKept) || maximumCount < 3)
        {
            return places;
        }

        var nearest = Enumerable.Range(1, maximumCount - 2).MinBy(place => Math.Abs(Math.Log((double)sortedPrices[places[place]] / (double)sortedPrices[alwaysKept])));
        places[nearest] = alwaysKept;
        places.Sort();
        return places;
    }

    private string SourceOf(string fileName, IReadOnlyList<PilotCard> cards)
    {
        var settings = options.Value;
        var rule = string.Join('|', [settings.MaximumShown.ToString(CultureInfo.InvariantCulture), .. settings.ExcludedSetTypes, catalogueOptions.Value.PictureAddressPattern, .. cards.Select(card => card.ScryfallIdentifier)]);
        return fileName + ":" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rule)))[..16];
    }

    private static string? OracleIdentifierOf(string line)
    {
        var start = line.IndexOf(OracleIdentifierProperty, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += OracleIdentifierProperty.Length;
        var end = line.IndexOf('"', start);
        return end < 0 ? null : line[start..end];
    }

    private bool IsPricedPaperPrinting(ScryfallCard card) =>
        card is { Language: "en", UnitedStatesDollarPrice: > 0m }
        && card.Games.Contains("paper", StringComparer.Ordinal)
        && !options.Value.ExcludedSetTypes.Contains(card.SetType, StringComparer.Ordinal);

    private MagicTheGatheringCardPrintings Summarise(List<ScryfallCard> printings, string followedIdentifier)
    {
        var sorted = printings
            .OrderBy(card => card.UnitedStatesDollarPrice)
            .ThenBy(card => card.ReleasedOn)
            .ThenBy(card => card.ScryfallIdentifier, StringComparer.Ordinal)
            .ToList();
        return new MagicTheGatheringCardPrintings(
            sorted.Count,
            [.. Spread([.. sorted.Select(card => card.UnitedStatesDollarPrice!.Value)], options.Value.MaximumShown, sorted.FindIndex(card => card.ScryfallIdentifier == followedIdentifier)).Select(index => sorted[index]).Select(card => new MagicTheGatheringPricedPrinting(
                card.ScryfallIdentifier,
                card.SetName,
                card.ReleasedOn?.Year,
                card.UnitedStatesDollarPrice!.Value,
                catalogueOptions.Value.PictureAddress(card.ScryfallIdentifier)))]);
    }
}
