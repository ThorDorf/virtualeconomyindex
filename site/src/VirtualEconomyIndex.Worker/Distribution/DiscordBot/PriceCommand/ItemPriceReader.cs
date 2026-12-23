using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;

/// <summary>Reads the price a bot tells: that of the version the page opens with.</summary>
public sealed class ItemPriceReader(IItemPageQuery items)
{
    /// <summary>Null when the item has no version with a page.</summary>
    public async Task<ItemPrice?> ReadAsync(FoundItem found, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(found);
        var page = await items.GetAsync(found.GameSlug, found.ItemSlug, cancellationToken).ConfigureAwait(false);
        var variant = page?.Variants.FirstOrDefault(candidate => candidate.Identifier == page.DefaultVariantIdentifier)
            ?? page?.Variants.FirstOrDefault(candidate => candidate.ReferencePrice is not null);
        return page is null || variant is null
            ? null
            : new ItemPrice(page.Variants.Count > 1 ? $"{page.Item.Name} ({variant.Label})" : page.Item.Name, page.Game.Name, found.PagePath, variant);
    }
}

/// <param name="Name">The item, with its version when it has several.</param>
/// <param name="GameName">The name of its game.</param>
/// <param name="PagePath">Its page.</param>
/// <param name="Variant">The version whose price is told; its price can be missing.</param>
public sealed record ItemPrice(string Name, string GameName, string PagePath, ItemPageVariantReadModel Variant);
