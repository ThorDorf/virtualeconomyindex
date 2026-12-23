using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the sets in 3 statements: the game, the items that name their set, and the offers for the parts and the whole sets.</summary>
internal sealed class HeroOutfitQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IHeroOutfitQuery
{
    private const string CacheKeyPrefix = "HeroOutfit";

    /// <summary>The attribute that only items of a set have. The provider translates no JSON column, so it is looked for as text.</summary>
    private const string SetPartsAttribute = "\"setParts\"";

    public async Task<IReadOnlyList<HeroOutfitReadModel>> GetAsync(string gameSlug, int minimumParts, decimal maximumTotalToWholeSet, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}Game:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new ItemListGameReadModel(candidate.Identifier, candidate.Slug, candidate.Name, candidate.ShortName))
                .FirstOrDefaultAsync(token),
            cancellationToken);
        return game is null
            ? []
            : await cachedQuery.GetOrCreateAsync(
                $"{CacheKeyPrefix}:{gameSlug}:{minimumParts}",
                QueryCachePolicyNames.ItemList,
                [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
                token => ReadAsync(game, minimumParts, maximumTotalToWholeSet, token),
                cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<HeroOutfitReadModel>?> ReadAsync(ItemListGameReadModel game, int minimumParts, decimal maximumTotalToWholeSet, CancellationToken cancellationToken)
    {
        var attributes = await context.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == game.Identifier && item.AttributesJson != null && item.AttributesJson.Contains(SetPartsAttribute))
            .Select(item => item.AttributesJson)
            .ToListAsync(cancellationToken);
        var sets = attributes
            .Select(GameAttributeSerializer.Deserialize<SteamGameItem>)
            .Where(item => item is { Hero: not null, SetName: not null, SetParts: not null })
            .Select(item => (Hero: item!.Hero!, SetName: item.SetName!, Parts: item.SetParts!))
            .Concat(KnownHeroSets.Of(game.Slug))
            .Where(set => set.Parts.Count >= minimumParts)
            .DistinctBy(set => (set.Hero, set.SetName))
            .ToList();
        if (sets.Count == 0)
        {
            return [];
        }

        var names = sets.SelectMany(set => set.Parts.Append(set.SetName)).Distinct(StringComparer.Ordinal).ToList();
        var offers = (await (
                from item in context.Set<Item>().AsNoTracking()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                join page in context.Set<PageIndexState>().AsNoTracking()
                    on item.Identifier equals page.EntityIdentifier
                where item.GameIdentifier == game.Identifier
                    && names.Contains(item.Name)
                    && item.ImageSourceUrl != null
                    && page.PageType == PageType.Item
                    && page.State != IndexState.Hidden
                    && referencePrice.LowestPrice > 0
                    && referencePrice.LowestMarketplaceIdentifier != null
                select new HeroOutfitPartReadModel(item.Name, page.UrlPath, item.ImageSourceUrl!, referencePrice.LowestPrice!.Value, referencePrice.LowestMarketplace!.Name))
            .ToListAsync(cancellationToken))
            .GroupBy(offer => offer.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.MinBy(offer => offer.LowestPrice)!, StringComparer.Ordinal);

        return sets
            .Where(set => set.Parts.All(offers.ContainsKey))
            .Select(set => new HeroOutfitReadModel(
                set.Hero,
                set.SetName,
                [.. set.Parts.Select(part => offers[part])],
                set.Parts.Contains(set.SetName) ? null : offers.GetValueOrDefault(set.SetName)))
            .Where(outfit => outfit.WholeSet is null || outfit.TotalPrice <= outfit.WholeSet.LowestPrice * maximumTotalToWholeSet)
            .OrderBy(outfit => outfit.WholeSet is null)
            .ThenByDescending(outfit => outfit.TotalPrice)
            .ThenBy(outfit => outfit.SetName, StringComparer.Ordinal)
            .ToList();
    }
}
