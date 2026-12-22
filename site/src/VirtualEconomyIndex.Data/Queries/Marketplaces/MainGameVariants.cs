#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>
/// The marketplace pages compare the marketplaces on the site's first game (the lowest <c>games.sort_order</c>, Counter-Strike 2):
/// their headings say so and their item links lead there, and most marketplaces sell nothing of the other games.
/// </summary>
internal static class MainGameVariants
{
    public static IQueryable<int> Identifiers(VirtualEconomyIndexDbContext context) =>
        context.Set<ItemVariant>()
            .Where(variant => context.Set<Game>().Any(game => game.Identifier == variant.GameIdentifier
                && game.SortOrder == context.Set<Game>().Min(first => first.SortOrder)))
            .Select(variant => variant.Identifier);
}
