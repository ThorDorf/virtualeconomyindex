using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.AccountServices.AlertItems;

/// <summary>
/// Finds the version that an item, version or case page shows, from the path of the page. The same path names an item in the
/// watchlist of the browser.
/// </summary>
public static class AlertItemPath
{
    private const string ItemsSegment = "items";
    private const string CasesSegment = "cases";

    public static async Task<AlertItem?> FindAsync(VirtualEconomyIndexDbContext context, string? path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var segments = (path ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments is not ([_, ItemsSegment or CasesSegment, _] or [_, ItemsSegment, _, _]))
        {
            return null;
        }

        var (gameSlug, itemSlug) = (segments[0], segments[2]);
        var variantSlug = segments.Length > 3 ? segments[3] : null;
        var variantIdentifier = await (
                from item in context.Set<Item>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on item.Identifier equals variant.ItemIdentifier
                where game.Slug == gameSlug && item.Slug == itemSlug
                    && (variantSlug == null ? variant.Identifier == item.DefaultVariantIdentifier : variant.Slug == variantSlug)
                select (int?)variant.Identifier)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        return variantIdentifier is { } identifier
            ? await AlertItemQuery.Build(context, [identifier]).SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false)
            : null;
    }
}
