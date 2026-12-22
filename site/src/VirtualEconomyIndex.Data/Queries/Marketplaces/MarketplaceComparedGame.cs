#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>
/// The game whose items the marketplace pages count. A share of all games would fall for every marketplace whenever a game with a
/// market of its own is added, and the pages speak of Counter-Strike 2 marketplaces.
/// </summary>
internal static class MarketplaceComparedGame
{
    internal const string Slug = "cs2";

    internal static IQueryable<int> ReadVariantIdentifiers(VirtualEconomyIndexDbContext context) =>
        context.Set<ItemVariant>().AsNoTracking().Where(variant => variant.Item!.Game!.Slug == Slug).Select(variant => variant.Identifier);
}
