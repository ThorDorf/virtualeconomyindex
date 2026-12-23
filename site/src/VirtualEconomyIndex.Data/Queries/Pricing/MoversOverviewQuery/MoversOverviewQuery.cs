#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Reads the 24 hour and 7 day rows of <c>movers_snapshots</c> of every released game in one statement and keeps the first of every item.</summary>
internal sealed class MoversOverviewQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IMoversOverviewQuery
{
    private const string CacheKeyPrefix = "MoversOverview";

    public async Task<MoversOverviewReadModel> GetAsync(int itemsPerDirection, int wallItemCount, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(itemsPerDirection);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(wallItemCount);

        return (await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{itemsPerDirection}:{wallItemCount}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.PricesAll],
            token => ReadAsync(itemsPerDirection, wallItemCount, token),
            cancellationToken))!;
    }

    private async Task<MoversOverviewReadModel?> ReadAsync(int itemsPerDirection, int wallItemCount, CancellationToken cancellationToken)
    {
        var rows = await (
                from mover in context.Set<MoversSnapshot>().AsNoTracking()
                where mover.WindowKey == MoversWindowKeys.Hours24 || mover.WindowKey == MoversWindowKeys.Days7
                join game in context.Set<Game>().AsNoTracking() on mover.GameIdentifier equals game.Identifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on mover.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals referencePrice.VariantIdentifier
                from itemPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                from container in context.Set<Container>().AsNoTracking()
                    .Where(candidate => candidate.ItemIdentifier == item.Identifier)
                    .DefaultIfEmpty()
                from containerPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                where game.IsReleased && (itemPage.UrlPath != null || containerPage.UrlPath != null)
                orderby game.SortOrder, game.Name, mover.Direction, mover.Position
                select new MoversOverviewRow
                {
                    GameSlug = game.Slug,
                    GameName = game.Name,
                    CurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault(),
                    WindowKey = mover.WindowKey,
                    Direction = mover.Direction,
                    CalculatedAtUtc = mover.CalculatedAtUtc,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    VariantLabel = variant.Label,
                    VariantSlug = variant.Slug,
                    ImageSourceUrl = item.ImageSourceUrl,
                    Price = mover.Price,
                    ChangePercent = mover.ChangePercent,
                    ContainerPagePath = containerPage.UrlPath,
                    ListedValue = referencePrice.ListedValue,
                    TradedCount = context.Set<MarketplaceListingSummary>()
                        .Where(summary => summary.VariantIdentifier == variant.Identifier)
                        .Sum(summary => (long?)summary.SalesCountLast24Hours),
                })
            .ToListAsync(cancellationToken);

        var games = rows
            .GroupBy(row => (row.GameSlug, row.GameName, row.CurrencyCode))
            .Select(game =>
            {
                // A game whose prices are too young or too quiet for a day shows its week instead of nothing.
                var window = game.GroupBy(row => row.WindowKey).OrderByDescending(candidate => candidate.Key == MoversWindowKeys.Hours24).First();
                return new MoversOverviewGameReadModel(
                    game.Key.GameSlug,
                    game.Key.GameName,
                    game.Key.CurrencyCode,
                    window.Key,
                    ItemsOf(window, MoversDirection.Gainers),
                    ItemsOf(window, MoversDirection.Losers),
                    WallItemsOf(window));
            })
            .ToList();

        return new MoversOverviewReadModel(
            games,
            rows.Count == 0 ? null : DateTime.SpecifyKind(rows.Max(row => row.CalculatedAtUtc), DateTimeKind.Utc));

        List<MoversOverviewItemReadModel> ItemsOf(IEnumerable<MoversOverviewRow> game, MoversDirection direction) =>
            [.. LargestMovesOf(game, direction, itemsPerDirection).Select(ItemOf)];

        // Rises and falls take turns, the largest first; the money in an item only decides the size of its tile.
        List<MoversOverviewItemReadModel> WallItemsOf(IEnumerable<MoversOverviewRow> game) =>
        [
            .. new[] { MoversDirection.Gainers, MoversDirection.Losers }
                .SelectMany(direction => LargestMovesOf(game, direction, wallItemCount).Select((row, position) => (Row: row, Position: position)))
                .OrderBy(move => move.Position)
                .Select(move => move.Row)
                .DistinctBy(row => row.ItemSlug)
                .Take(wallItemCount)
                .OrderByDescending(row => row.MarketValue)
                .Select(ItemOf),
        ];

        static IEnumerable<MoversOverviewRow> LargestMovesOf(IEnumerable<MoversOverviewRow> game, MoversDirection direction, int count) =>
            game.Where(row => row.Direction == direction).DistinctBy(row => row.ItemSlug).Take(count);

        static MoversOverviewItemReadModel ItemOf(MoversOverviewRow row) => new(
            row.ItemName, row.ItemSlug, row.VariantLabel, row.VariantSlug, row.ImageSourceUrl, row.Price, row.ChangePercent, row.ContainerPagePath);
    }
}
