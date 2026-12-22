using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the released games with their item counts in one statement (the item count is a correlated count of <c>items</c>).</summary>
internal sealed class GameListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IGameListQuery
{
    private const string CacheKey = "GameList";

    public async Task<GameListReadModel> GetAsync(CancellationToken cancellationToken)
    {
        var readModel = await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.GameHub,
            [CacheTags.Home],
            token => ReadAsync(token),
            cancellationToken);

        return readModel ?? new GameListReadModel([]);
    }

    private async Task<GameListReadModel?> ReadAsync(CancellationToken cancellationToken)
    {
        var games = await context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.IsReleased)
            .OrderBy(game => game.SortOrder)
            .ThenBy(game => game.Name)
            .Select(game => new GameListEntryReadModel(
                game.Identifier,
                game.Slug,
                game.Name,
                game.ShortName,
                context.Set<Item>().Count(item => item.GameIdentifier == game.Identifier),
                context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new GameListReadModel(games);
    }
}
