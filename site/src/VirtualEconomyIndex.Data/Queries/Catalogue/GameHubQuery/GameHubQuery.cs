using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the game hub in at most 7 statements: the game (cached on its own, so the read model carries the tags
/// <c>game:{id}</c> and <c>prices:{id}</c>), the categories, the live indexes, the capitalisation series, the movers of both
/// directions, the newest items and the newest containers.
/// </summary>
internal sealed class GameHubQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IGameHubQuery
{
    internal const int CapitalisationDayCount = 30;
    internal const int MoversListSize = 5;
    internal const int NewestItemCount = 6;
    internal const int NewestContainerCount = 6;
    internal const int ChangePercentDecimals = 4;

    private const string CacheKeyPrefix = "GameHub";
    private const string IdentifiersCacheKeyPrefix = "GameHubIdentifiers";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<GameHubReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{IdentifiersCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.GameHub,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new GameHubIdentifiers(candidate.Identifier, candidate.Slug, candidate.Name))
                .FirstOrDefaultAsync(token),
            cancellationToken);

        if (game is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.GameHub,
            [CacheTags.Game(game.Identifier), CacheTags.Prices(game.Identifier)],
            token => ReadAsync(game, token),
            cancellationToken);
    }

    private async Task<GameHubReadModel?> ReadAsync(GameHubIdentifiers game, CancellationToken cancellationToken)
    {
        var categories = await ReadCategoriesAsync(game.Identifier, cancellationToken);
        var indexes = await ReadIndexesAsync(game.Identifier, cancellationToken);
        var capitalisationSeries = await ReadCapitalisationSeriesAsync(game.Identifier, cancellationToken);
        var movers = await ReadMoversAsync(game.Identifier, cancellationToken);
        var newestItems = await ReadNewestItemsAsync(game.Identifier, cancellationToken);
        var newestContainers = await ReadNewestContainersAsync(game.Identifier, cancellationToken);

        return new GameHubReadModel(
            new GameHubGameReadModel(game.Identifier, game.Slug, game.Name),
            categories,
            indexes,
            capitalisationSeries,
            ToMovers(movers, MoversDirection.Gainers),
            ToMovers(movers, MoversDirection.Losers),
            newestItems,
            newestContainers);
    }

    private async Task<IReadOnlyList<GameHubCategoryReadModel>> ReadCategoriesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var rows = await context.Set<ItemCategory>()
            .AsNoTracking()
            .Where(category => category.GameIdentifier == gameIdentifier)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Path)
            .Select(category => new
            {
                category.Path,
                category.Name,
                category.ItemCount,
                ImageSourceUrl = context.Set<Item>()
                    .Where(item => item.CategoryIdentifier == category.Identifier && item.ImageSourceUrl != null)
                    .OrderBy(item => item.Identifier)
                    .Select(item => item.ImageSourceUrl)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new GameHubCategoryReadModel(row.Path, row.Name, row.ItemCount, row.Path.Count(character => character == '/') + 1)
            {
                ImageSourceUrl = row.ImageSourceUrl,
            })
            .ToList();
    }

    private async Task<IReadOnlyList<GameHubIndexReadModel>> ReadIndexesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var rows = await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(index => index.GameIdentifier == gameIdentifier && index.Status == IndexStatus.Live)
            .OrderBy(index => index.Slug)
            .Select(index => new { index.Slug, index.Name, index.CurrentValue, index.PreviousCloseValue })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new GameHubIndexReadModel(
                row.Slug,
                row.Name,
                row.CurrentValue,
                row.PreviousCloseValue,
                row is { CurrentValue: { } current, PreviousCloseValue: { } previous and not 0m }
                    ? Math.Round((current - previous) / previous * 100m, ChangePercentDecimals, MidpointRounding.AwayFromZero)
                    : null))
            .ToList();
    }

    private async Task<IReadOnlyList<GameHubCapitalisationPointReadModel>> ReadCapitalisationSeriesAsync(
        short gameIdentifier,
        CancellationToken cancellationToken)
    {
        var rows = await context.Set<MarketCapitalisationSnapshot>()
            .AsNoTracking()
            .Where(snapshot => snapshot.ScopeType == CapitalisationScopeType.Game
                && snapshot.ScopeIdentifier == gameIdentifier
                && snapshot.IsDailyClose
                && snapshot.ListedValue > 0m) // A close of 0 was taken before the first prices.
            .OrderByDescending(snapshot => snapshot.SnapshotAtUtc)
            .Take(CapitalisationDayCount)
            .Select(snapshot => new { snapshot.SnapshotAtUtc, snapshot.ListedValue })
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(row => row.SnapshotAtUtc)
            .Select(row => new GameHubCapitalisationPointReadModel(DateOnly.FromDateTime(row.SnapshotAtUtc), row.ListedValue))
            .ToList();
    }

    private async Task<List<GameHubMoverRow>> ReadMoversAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from mover in context.Set<MoversSnapshot>().AsNoTracking()
                where mover.GameIdentifier == gameIdentifier
                    && mover.WindowKey == MoversWindowKeys.Hours24
                    && mover.Position <= MoversListSize
                join variant in context.Set<ItemVariant>().AsNoTracking() on mover.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                orderby mover.Position
                select new GameHubMoverRow
                {
                    Direction = mover.Direction,
                    Position = mover.Position,
                    ItemIdentifier = item.Identifier,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    VariantSlug = variant.Slug,
                    VariantLabel = variant.Label,
                    ImageFileName = item.ImageFileName,
                    ImageSourceUrl = item.ImageSourceUrl,
                    Price = mover.Price,
                    PreviousPrice = mover.PreviousPrice,
                    ChangePercent = mover.ChangePercent,
                    CalculatedAtUtc = mover.CalculatedAtUtc,
                })
            .ToListAsync(cancellationToken);
    }

    private static List<GameHubMoverReadModel> ToMovers(List<GameHubMoverRow> rows, MoversDirection direction)
    {
        return rows
            .Where(row => row.Direction == direction)
            .OrderBy(row => row.Position)
            .Select(row => new GameHubMoverReadModel(
                row.Position,
                row.ItemIdentifier,
                row.ItemName,
                row.ItemSlug,
                row.VariantSlug,
                row.VariantLabel,
                row.ImageFileName,
                row.ImageSourceUrl,
                new PriceReadModel(row.Price, ReferenceCurrencyCode, null, null, AsUtc(row.CalculatedAtUtc)),
                row.PreviousPrice,
                row.ChangePercent))
            .ToList();
    }

    private async Task<IReadOnlyList<GameHubItemReadModel>> ReadNewestItemsAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                where item.GameIdentifier == gameIdentifier
                    && item.ItemClass!.TemplateName == ItemClassTemplate.Item
                    && item.ReleasedOn != null
                orderby item.ReleasedOn descending, item.Identifier descending
                select new GameHubItemRow
                {
                    Identifier = item.Identifier,
                    Name = item.Name,
                    Slug = item.Slug,
                    ImageFileName = item.ImageFileName,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ReleasedOnYear = item.ReleasedOn!.Value.Year,
                    ReleasedOnMonth = item.ReleasedOn.Value.Month,
                    ReleasedOnDay = item.ReleasedOn.Value.Day,
                    RarityName = item.Rarity!.Name,
                    RarityColourHex = item.Rarity.ColourHex,
                    ReferencePrice = context.Set<ReferencePrice>()
                        .Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier)
                        .Select(price => (decimal?)price.Price)
                        .FirstOrDefault(),
                    ReferenceCalculatedAtUtc = context.Set<ReferencePrice>()
                        .Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier)
                        .Select(price => (DateTime?)price.CalculatedAtUtc)
                        .FirstOrDefault(),
                })
            .Take(NewestItemCount)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new GameHubItemReadModel(
                row.Identifier,
                row.Name,
                row.Slug,
                row.ImageFileName,
                row.ImageSourceUrl,
                row.ReleasedOn,
                row.RarityName,
                row.RarityColourHex,
                ToReferencePrice(row)))
            .ToList();
    }

    private async Task<IReadOnlyList<GameHubContainerReadModel>> ReadNewestContainersAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var rows = await (
                from container in context.Set<Container>().AsNoTracking()
                let item = container.Item!
                where item.GameIdentifier == gameIdentifier
                    && container.ContainerType == ContainerType.Case
                    && item.ReleasedOn != null
                    && context.Set<ReferencePrice>().Any(price => price.VariantIdentifier == item.DefaultVariantIdentifier && price.Price != null)
                orderby item.ReleasedOn descending, container.Identifier descending
                select new GameHubItemRow
                {
                    Identifier = item.Identifier,
                    Name = item.Name,
                    Slug = item.Slug,
                    ImageFileName = item.ImageFileName,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ReleasedOnYear = item.ReleasedOn!.Value.Year,
                    ReleasedOnMonth = item.ReleasedOn.Value.Month,
                    ReleasedOnDay = item.ReleasedOn.Value.Day,
                    ContainerType = container.ContainerType.ToString(),
                    ReferencePrice = context.Set<ReferencePrice>()
                        .Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier)
                        .Select(price => (decimal?)price.Price)
                        .FirstOrDefault(),
                    ReferenceCalculatedAtUtc = context.Set<ReferencePrice>()
                        .Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier)
                        .Select(price => (DateTime?)price.CalculatedAtUtc)
                        .FirstOrDefault(),
                    ReturnRatio = context.Set<ContainerValuationDaily>()
                        .Where(valuation => valuation.ContainerIdentifier == container.Identifier)
                        .OrderByDescending(valuation => valuation.ValuationDate)
                        .Select(valuation => (decimal?)valuation.ReturnRatio)
                        .FirstOrDefault(),
                })
            .Take(NewestContainerCount)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new GameHubContainerReadModel(
                row.Identifier,
                row.Name,
                row.Slug,
                row.ContainerType ?? string.Empty,
                row.ImageFileName,
                row.ImageSourceUrl,
                row.ReleasedOn,
                ToReferencePrice(row),
                row.ReturnRatio))
            .ToList();
    }

    private static PriceReadModel? ToReferencePrice(GameHubItemRow row) =>
        row is { ReferencePrice: { } amount, ReferenceCalculatedAtUtc: { } calculatedAtUtc }
            ? new PriceReadModel(amount, ReferenceCurrencyCode, null, null, AsUtc(calculatedAtUtc))
            : null;

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
