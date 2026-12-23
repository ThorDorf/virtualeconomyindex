using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

internal sealed class GameShowpieceQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    IGameListQuery gameListQuery,
    IOptions<GameShowpieceQueryOptions> options,
    TimeProvider timeProvider) : IGameShowpieceQuery
{
    private const string CacheKey = "GameShowpieces";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(CancellationToken cancellationToken) =>
        await cachedQuery.GetOrCreateAsync(CacheKey, QueryCachePolicyNames.Home, [CacheTags.Home, CacheTags.PricesAll], ReadAsync, cancellationToken) ?? [];

    private async Task<GameShowpieceReadModel[]?> ReadAsync(CancellationToken cancellationToken)
    {
        var games = (await gameListQuery.GetAsync(cancellationToken)).Games;
        var chosen = new List<(GameListEntryReadModel Game, ShowpieceRow Item)>();
        foreach (var game in games)
        {
            var priced = PricedItems(game.GameIdentifier);
            var famous = options.Value.ItemSlugs.TryGetValue(game.Slug, out var slug)
                ? await priced.FirstOrDefaultAsync(item => item.Slug == slug, cancellationToken)
                : null;
            var item = famous ?? await priced
                .OrderBy(candidate => candidate.ImageSourceUrl == null)
                .ThenByDescending(candidate => candidate.Price)
                .ThenBy(candidate => candidate.Identifier)
                .FirstOrDefaultAsync(cancellationToken);
            if (item is not null)
            {
                chosen.Add((game, item));
            }
        }

        var variants = chosen.Select(entry => entry.Item.VariantIdentifier).ToList();
        var firstDate = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(1 - options.Value.HistoryDays);
        var closes = (await context.Set<ReferencePriceDaily>()
                .AsNoTracking()
                .Where(day => variants.Contains(day.VariantIdentifier) && day.ClosePrice != null && day.PriceDate >= firstDate)
                .OrderBy(day => day.PriceDate)
                .Select(day => new { day.VariantIdentifier, day.PriceDate.Year, day.PriceDate.Month, day.PriceDate.Day, Close = day.ClosePrice!.Value })
                .ToListAsync(cancellationToken))
            .ToLookup(day => day.VariantIdentifier, day => new SparklinePointReadModel(new DateOnly(day.Year, day.Month, day.Day), day.Close));

        return [.. chosen.Select(entry => new GameShowpieceReadModel(
            entry.Game.Slug,
            entry.Item.Name,
            entry.Item.Slug,
            entry.Item.ImageSourceUrl,
            entry.Item.IsPageServed,
            entry.Item.Price,
            entry.Game.NativeCurrencyCode ?? ReferenceCurrencyCode,
            DateTime.SpecifyKind(entry.Item.CalculatedAtUtc, DateTimeKind.Utc),
            [.. closes[entry.Item.VariantIdentifier]]))];
    }

    private IQueryable<ShowpieceRow> PricedItems(short gameIdentifier) =>
        from item in context.Set<Item>().AsNoTracking()
        join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
        where item.GameIdentifier == gameIdentifier && item.Status == ItemStatus.Active && price.Price != null
        select new ShowpieceRow
        {
            Identifier = item.Identifier,
            VariantIdentifier = price.VariantIdentifier,
            Name = item.Name,
            Slug = item.Slug,
            ImageSourceUrl = item.ImageSourceUrl,
            Price = price.Price!.Value,
            CalculatedAtUtc = price.CalculatedAtUtc,
            IsPageServed = context.Set<PageIndexState>().Any(state =>
                state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden),
        };

    private sealed class ShowpieceRow
    {
        public int Identifier { get; init; }

        public int VariantIdentifier { get; init; }

        public string Name { get; init; } = string.Empty;

        public string Slug { get; init; } = string.Empty;

        public string? ImageSourceUrl { get; init; }

        public decimal Price { get; init; }

        public DateTime CalculatedAtUtc { get; init; }

        public bool IsPageServed { get; init; }
    }
}
