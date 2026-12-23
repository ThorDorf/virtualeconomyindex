using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>
/// The list of pilot cards. It is chosen once by <see cref="PilotCardSelector"/> from the bulk file the Scryfall connector
/// prepared, and written to <c>pilot-cards.json</c> in the connector's folder under <c>App_Data</c>, which a publish never
/// touches. From then on the file is read and the rule never runs again (URL-5).
/// </summary>
public sealed class PilotCardListStore(
    IConnectorDataDirectory connectorDataDirectory,
    IOptions<MagicTheGatheringCatalogueImportJobOptions> options,
    TimeProvider timeProvider)
{
    public const string FileName = "pilot-cards.json";

    /// <summary>The frozen list, or null when none was chosen yet.</summary>
    public async Task<IReadOnlyList<PilotCard>?> ReadAsync(CancellationToken cancellationToken)
    {
        var path = ListPath();
        return File.Exists(path)
            ? PilotCardList.Deserialize(await File.ReadAllTextAsync(path, cancellationToken))
            : null;
    }

    /// <summary>Chooses the cards and freezes the list; null while the connector has not prepared a bulk file.</summary>
    /// <exception cref="PilotCardSelectionException">The file holds fewer cards than the minimum; nothing was written.</exception>
    /// <exception cref="TimeoutException">The file could not be read before <paramref name="deadlineUtc"/>; nothing was written.</exception>
    public async Task<IReadOnlyList<PilotCard>?> SelectAsync(DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var path = ListPath();
        if (ScryfallBulkFile.FindPrepared(Path.GetDirectoryName(path)!) is not { } bulkFilePath)
        {
            return null;
        }

        var settings = options.Value;
        var selector = new PilotCardSelector(new PilotCardSelectionOptions(
            settings.MinimumPriceUnitedStatesDollars,
            settings.MaximumCards,
            settings.MinimumCards,
            settings.ExcludedSetTypes,
            settings.ExcludedSetCodes,
            DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-settings.PreferredPrintingAgeDays)));
        await using (var file = File.OpenRead(bulkFilePath))
        await using (var decompressed = new GZipStream(file, CompressionMode.Decompress))
        using (var reader = new StreamReader(decompressed, Encoding.UTF8))
        {
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                if (timeProvider.GetUtcNow().UtcDateTime >= deadlineUtc)
                {
                    throw new TimeoutException($"'{bulkFilePath}' was not read completely before the end of the step; the pilot cards are chosen at a later step.");
                }

                if (!string.IsNullOrWhiteSpace(line))
                {
                    selector.Add(ScryfallCardLineParser.Parse(line));
                }
            }
        }

        var cards = selector.Select();
        var partialPath = path + ".partial";
        await File.WriteAllTextAsync(partialPath, PilotCardList.Serialize(cards), cancellationToken);
        File.Move(partialPath, path);
        return cards;
    }

    private string ListPath() => Path.Combine(connectorDataDirectory.GetDirectory(ScryfallConnector.StaticConnectorName), FileName);
}
