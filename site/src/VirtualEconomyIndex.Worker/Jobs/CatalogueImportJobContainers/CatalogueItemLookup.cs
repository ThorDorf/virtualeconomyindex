using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>Reads the identifier and rarity of every item of a game by source key, so the steps resolve the source's references.</summary>
internal static class CatalogueItemLookup
{
    /// <summary>
    /// The source lists some skins twice under one name (two models of the same skin). Decision DATA-8 gives the variants, and with
    /// them the prices and the page, to one of the two, so <see cref="Entry.PricedIdentifier"/> of the other names that one.
    /// </summary>
    public static async Task<Dictionary<string, Entry>> ReadAsync(
        VirtualEconomyIndexDbContext database,
        short gameIdentifier,
        CancellationToken cancellationToken)
    {
        var items = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier)
            .Select(item => new
            {
                item.Identifier,
                item.SourceKey,
                item.Name,
                item.RarityIdentifier,
                HasVariants = database.Set<ItemVariant>().Any(variant => variant.ItemIdentifier == item.Identifier),
            })
            .ToListAsync(cancellationToken);
        var pricedByName = items
            .Where(item => item.HasVariants)
            .GroupBy(item => item.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Min(item => item.Identifier), StringComparer.Ordinal);

        return items.ToDictionary(
            item => item.SourceKey,
            item => new Entry(
                item.Identifier,
                item.SourceKey,
                item.RarityIdentifier,
                !item.HasVariants && pricedByName.TryGetValue(item.Name, out var priced) ? priced : item.Identifier),
            StringComparer.Ordinal);
    }

    /// <summary>The items whose place in a container or collection belongs to another item of the same name.</summary>
    public static List<int> ReplacedIdentifiers(Dictionary<string, Entry> items) =>
        [.. items.Values.Where(item => item.PricedIdentifier != item.Identifier).Select(item => item.Identifier)];

    internal sealed record Entry(int Identifier, string SourceKey, short? RarityIdentifier, int PricedIdentifier);
}
