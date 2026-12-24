#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads the movers in at most 2 statements: the game (cached on its own, because the tags need its identifier) and the
/// rows of <c>movers_snapshots</c> (unique key <c>uq_movers_snapshots_game_window_direction_position</c>) joined to variants,
/// items and, for the liquidity score, <c>reference_prices</c>.
/// </summary>
internal sealed class MoversQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IMoversQuery
{
    private const string CacheKeyPrefix = "Movers";
    private const string GameCacheKeyPrefix = "MoversGame";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<MoversReadModel?> GetAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(windowKey);

        if (!MoversWindowKeys.IsValid(windowKey))
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"The window key '{windowKey}' is not one of: {string.Join(", ", MoversWindowKeys.All)}."),
                nameof(windowKey));
        }

        if (!Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "The direction is not a defined value.");
        }

        MoversGameReadModel? game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new MoversGameReadModel(
                    candidate.Identifier,
                    candidate.Slug,
                    candidate.Name,
                    candidate.ShortName,
                    context.Set<Currency>().Where(currency => currency.Identifier == candidate.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault()))
                .FirstOrDefaultAsync(token),
            cancellationToken);

        if (game is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{windowKey}:{direction}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game, windowKey, direction, token),
            cancellationToken);
    }

    private async Task<MoversReadModel?> ReadAsync(MoversGameReadModel game, string windowKey, MoversDirection direction, CancellationToken cancellationToken)
    {
        List<MoversRowSource> sources = await (
                from mover in context.Set<MoversSnapshot>().AsNoTracking()
                where mover.GameIdentifier == game.Identifier && mover.WindowKey == windowKey && mover.Direction == direction
                join variant in context.Set<ItemVariant>().AsNoTracking() on mover.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on mover.VariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                orderby mover.Position
                select new MoversRowSource
                {
                    Position = mover.Position,
                    VariantIdentifier = mover.VariantIdentifier,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    VariantLabel = variant.Label,
                    VariantSlug = variant.Slug,
                    ImageFileName = item.ImageFileName,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ItemClassKey = item.ItemClass!.ClassKey,
                    Price = mover.Price,
                    PreviousPrice = mover.PreviousPrice,
                    ChangePercent = mover.ChangePercent,
                    LiquidityScore = (int?)referencePrice!.LiquidityScore,
                    ContainerUrlPath = (
                        from container in context.Set<Container>().AsNoTracking()
                        where container.ItemIdentifier == item.Identifier
                        join page in context.Set<PageIndexState>().AsNoTracking() on (int?)container.Identifier equals page.EntityIdentifier
                        where page.PageType == PageType.Container
                        select page.UrlPath).FirstOrDefault(),
                    CalculatedAtUtc = mover.CalculatedAtUtc,
                })
            .ToListAsync(cancellationToken);

        List<MoversRowReadModel> rows = sources
            .Select(source => new MoversRowReadModel(
                source.Position,
                source.VariantIdentifier,
                source.ItemName,
                source.ItemSlug,
                source.VariantLabel,
                source.VariantSlug,
                source.ImageFileName,
                source.ImageSourceUrl,
                new PriceReadModel(source.Price, game.NativeCurrencyCode ?? ReferenceCurrencyCode, null, null, AsUtc(source.CalculatedAtUtc)),
                source.PreviousPrice,
                source.ChangePercent,
                source.LiquidityScore,
                source.ItemClassKey)
            {
                ContainerUrlPath = source.ContainerUrlPath,
            })
            .ToList();

        DateTime? calculatedAtUtc = sources.Count == 0 ? null : AsUtc(sources.Max(source => source.CalculatedAtUtc));
        return new MoversReadModel(game, windowKey, direction, calculatedAtUtc, rows);
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
