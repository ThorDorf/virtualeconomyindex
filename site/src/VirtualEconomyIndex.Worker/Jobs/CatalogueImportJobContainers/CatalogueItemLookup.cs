using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>Reads the identifier and rarity of every item of a game by source key, so the steps resolve the source's references.</summary>
internal static class CatalogueItemLookup
{
    public static async Task<Dictionary<string, Entry>> ReadAsync(
        VirtualEconomyIndexDbContext database,
        short gameIdentifier,
        CancellationToken cancellationToken) =>
        await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier)
            .Select(item => new Entry(item.Identifier, item.SourceKey, item.RarityIdentifier))
            .ToDictionaryAsync(entry => entry.SourceKey, StringComparer.Ordinal, cancellationToken);

    internal sealed record Entry(int Identifier, string SourceKey, short? RarityIdentifier);
}
