#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>
/// Reads a release page in at most 5 statements: the game (cached on its own, because the cache tags need its identifier),
/// the update with its content page (unique key <c>uq_game_updates_game_identifier_slug</c>), the released entities (primary
/// key of <c>game_update_entities</c>; items, containers and collections in one union), the game's first live index, and the
/// movers since the update (<c>reference_price_daily</c> through <c>ix_reference_price_daily_price_date</c>).
/// </summary>
internal sealed class UpdatePageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    IOptions<UpdatePageMoversOptions> options) : IUpdatePageQuery
{
    internal const int MoversListSize = 6;

    private const string CacheKeyPrefix = "UpdatePage";
    private const string GameCacheKeyPrefix = "UpdatePageGame";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<UpdatePageReadModel?> GetAsync(string gameSlug, string updateSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(updateSlug);

        UpdatePageGameReadModel? game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.Editorial,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new UpdatePageGameReadModel(candidate.Identifier, candidate.Slug, candidate.Name))
                .FirstOrDefaultAsync(token),
            cancellationToken);

        if (game is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{updateSlug}",
            QueryCachePolicyNames.Editorial,
            [CacheTags.Content, CacheTags.Prices(game.Identifier)],
            token => ReadAsync(game, updateSlug, token),
            cancellationToken);
    }

    private async Task<UpdatePageReadModel?> ReadAsync(UpdatePageGameReadModel game, string updateSlug, CancellationToken cancellationToken)
    {
        short gameIdentifier = game.Identifier;

        var row = await (from update in context.Set<GameUpdate>().AsNoTracking()
                         join page in context.Set<ContentPage>().AsNoTracking() on update.ContentPageIdentifier equals (int?)page.Identifier into pages
                         from page in pages.DefaultIfEmpty()
                         where update.GameIdentifier == gameIdentifier && update.Slug == updateSlug && update.Status == GameUpdateStatus.Published
                         select new
                         {
                             update.Identifier,
                             update.UpdateType,
                             update.Title,
                             update.Slug,
                             update.SourceUrl,
                             update.PublishedAtUtc,
                             update.EndsAtUtc,
                             update.EventModeStartedAtUtc,
                             update.EventModeEndedAtUtc,
                             update.IndexValueBefore,
                             HasContent = page != null,
                             ContentTitle = page == null ? null : page.Title,
                             ContentDescription = page == null ? null : page.Description,
                             ContentSourcePath = page == null ? null : page.SourcePath,
                             ContentUrlPath = page == null ? null : page.UrlPath,
                             ContentAuthorSlug = page == null ? null : page.AuthorSlug,
                             PublishedOnYear = page == null || !page.PublishedOn.HasValue ? (int?)null : page.PublishedOn.Value.Year,
                             PublishedOnMonth = page == null || !page.PublishedOn.HasValue ? (int?)null : page.PublishedOn.Value.Month,
                             PublishedOnDay = page == null || !page.PublishedOn.HasValue ? (int?)null : page.PublishedOn.Value.Day,
                             UpdatedOnYear = page == null ? (int?)null : page.UpdatedOn.Year,
                             UpdatedOnMonth = page == null ? (int?)null : page.UpdatedOn.Month,
                             UpdatedOnDay = page == null ? (int?)null : page.UpdatedOn.Day,
                         })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        int updateIdentifier = row.Identifier;
        DateTime publishedAtUtc = AsUtc(row.PublishedAtUtc);

        UpdatePageContentReadModel? content = row.HasContent
            ? new UpdatePageContentReadModel(
                row.ContentTitle!,
                row.ContentDescription!,
                row.ContentSourcePath!,
                row.ContentUrlPath!,
                row.ContentAuthorSlug,
                row.PublishedOnYear is { } year ? new DateOnly(year, row.PublishedOnMonth!.Value, row.PublishedOnDay!.Value) : null,
                new DateOnly(row.UpdatedOnYear!.Value, row.UpdatedOnMonth!.Value, row.UpdatedOnDay!.Value))
            : null;

        var updateReadModel = new UpdatePageUpdateReadModel(
            row.Identifier,
            row.UpdateType,
            row.Title,
            row.Slug,
            row.SourceUrl,
            publishedAtUtc,
            AsUtcOrNull(row.EndsAtUtc),
            AsUtcOrNull(row.EventModeStartedAtUtc),
            AsUtcOrNull(row.EventModeEndedAtUtc));

        // The released entities: three inner-joined branches of the same shape, in one union.
        IQueryable<UpdatePageEntityRow> itemRows =
            from entity in context.Set<GameUpdateEntity>().AsNoTracking()
            where entity.GameUpdateIdentifier == updateIdentifier && entity.EntityType == GameUpdateEntityType.Item
            join item in context.Set<Item>().AsNoTracking() on entity.EntityIdentifier equals item.Identifier
            join reference in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)reference.VariantIdentifier into references
            from reference in references.DefaultIfEmpty()
            select new UpdatePageEntityRow
            {
                EntityType = entity.EntityType,
                EntityIdentifier = entity.EntityIdentifier,
                Name = item.Name,
                Slug = item.Slug,
                ImageFileName = item.ImageFileName,
                ImageSourceUrl = item.ImageSourceUrl,
                FirstObservedPrice = entity.FirstObservedPrice,
                FirstObservedAtUtc = entity.FirstObservedAtUtc,
                ReferencePrice = reference == null ? null : reference.Price,
                ReferenceCalculatedAtUtc = reference == null ? null : (DateTime?)reference.CalculatedAtUtc,
                UrlPath = ServedPages(PageType.Item).Where(page => page.EntityIdentifier == entity.EntityIdentifier).Select(page => page.UrlPath).FirstOrDefault(),
            };

        IQueryable<UpdatePageEntityRow> containerRows =
            from entity in context.Set<GameUpdateEntity>().AsNoTracking()
            where entity.GameUpdateIdentifier == updateIdentifier && entity.EntityType == GameUpdateEntityType.Container
            join container in context.Set<Container>().AsNoTracking() on entity.EntityIdentifier equals container.Identifier
            join item in context.Set<Item>().AsNoTracking() on container.ItemIdentifier equals item.Identifier
            join reference in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)reference.VariantIdentifier into references
            from reference in references.DefaultIfEmpty()
            select new UpdatePageEntityRow
            {
                EntityType = entity.EntityType,
                EntityIdentifier = entity.EntityIdentifier,
                Name = item.Name,
                Slug = item.Slug,
                ImageFileName = item.ImageFileName,
                ImageSourceUrl = item.ImageSourceUrl,
                FirstObservedPrice = entity.FirstObservedPrice,
                FirstObservedAtUtc = entity.FirstObservedAtUtc,
                ReferencePrice = reference == null ? null : reference.Price,
                ReferenceCalculatedAtUtc = reference == null ? null : (DateTime?)reference.CalculatedAtUtc,
                UrlPath = ServedPages(PageType.Container).Where(page => page.EntityIdentifier == entity.EntityIdentifier).Select(page => page.UrlPath).FirstOrDefault(),
            };

        IQueryable<UpdatePageEntityRow> collectionRows =
            from entity in context.Set<GameUpdateEntity>().AsNoTracking()
            where entity.GameUpdateIdentifier == updateIdentifier && entity.EntityType == GameUpdateEntityType.Collection
            join collection in context.Set<Collection>().AsNoTracking() on entity.EntityIdentifier equals collection.Identifier
            select new UpdatePageEntityRow
            {
                EntityType = entity.EntityType,
                EntityIdentifier = entity.EntityIdentifier,
                Name = collection.Name,
                Slug = collection.Slug,
                ImageFileName = null,
                ImageSourceUrl = null,
                FirstObservedPrice = null,
                FirstObservedAtUtc = null,
                ReferencePrice = null,
                ReferenceCalculatedAtUtc = null,
                UrlPath = ServedPages(PageType.Collection).Where(page => page.EntityIdentifier == entity.EntityIdentifier).Select(page => page.UrlPath).FirstOrDefault(),
            };

        List<UpdatePageEntityRow> entityRows = await itemRows.Concat(containerRows).Concat(collectionRows).ToListAsync(cancellationToken);

        List<UpdatePageEntityReadModel> entities = entityRows
            .OrderBy(entityRow => entityRow.EntityType)
            .ThenBy(entityRow => entityRow.Name, StringComparer.Ordinal)
            .Select(ToEntityReadModel)
            .ToList();

        UpdatePageIndexEffectReadModel? indexEffect = await ReadIndexEffectAsync(gameIdentifier, row.IndexValueBefore, cancellationToken);

        (List<UpdatePageMoverReadModel> gainers, List<UpdatePageMoverReadModel> losers) =
            await ReadMoversAsync(gameIdentifier, DateOnly.FromDateTime(publishedAtUtc), cancellationToken);

        return new UpdatePageReadModel(game, updateReadModel, content, entities, indexEffect, gainers, losers);
    }

    private IQueryable<PageIndexState> ServedPages(PageType pageType) =>
        context.Set<PageIndexState>().Where(page => page.PageType == pageType && page.State != IndexState.Hidden);

    private static UpdatePageEntityReadModel ToEntityReadModel(UpdatePageEntityRow row)
    {
        PriceReadModel? current = row.ReferencePrice is { } price && row.ReferenceCalculatedAtUtc is { } calculatedAtUtc
            ? new PriceReadModel(price, ReferenceCurrencyCode, null, null, AsUtc(calculatedAtUtc))
            : null;

        return new UpdatePageEntityReadModel(
            row.EntityType,
            row.EntityIdentifier,
            row.Name,
            row.Slug,
            row.ImageFileName,
            row.ImageSourceUrl,
            row.FirstObservedPrice,
            AsUtcOrNull(row.FirstObservedAtUtc),
            current,
            ChangePercent(row.FirstObservedPrice, current?.Amount))
        {
            UrlPath = row.UrlPath,
        };
    }

    private async Task<UpdatePageIndexEffectReadModel?> ReadIndexEffectAsync(short gameIdentifier, decimal? valueBefore, CancellationToken cancellationToken)
    {
        // The game's first live index is the one with the lowest identifier.
        var index = await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(candidate => candidate.GameIdentifier == gameIdentifier && candidate.Status == IndexStatus.Live)
            .OrderBy(candidate => candidate.Identifier)
            .Select(candidate => new { candidate.Slug, candidate.Name, candidate.CurrentValue })
            .FirstOrDefaultAsync(cancellationToken);

        if (index?.CurrentValue is not { } currentValue || valueBefore is not { } before)
        {
            return null;
        }

        return new UpdatePageIndexEffectReadModel(index.Slug, index.Name, before, currentValue, ChangePercent(before, currentValue));
    }

    private async Task<(List<UpdatePageMoverReadModel> Gainers, List<UpdatePageMoverReadModel> Losers)> ReadMoversAsync(
        short gameIdentifier,
        DateOnly updateDate,
        CancellationToken cancellationToken)
    {
        decimal minimumPrice = options.Value.MinimumPrice;
        int minimumMarketplaces = options.Value.MinimumMarketplaces;

        // Every variant with a close on the update's date and a current reference price, minimums applied.
        IQueryable<UpdatePageMoverRow> Candidates(bool isGainer)
        {
            var source =
                from daily in context.Set<ReferencePriceDaily>().AsNoTracking()
                where daily.PriceDate == updateDate && daily.ClosePrice > 0
                join reference in context.Set<ReferencePrice>().AsNoTracking() on daily.VariantIdentifier equals reference.VariantIdentifier
                where reference.Price != null && reference.Price >= minimumPrice && reference.MarketplaceCount >= minimumMarketplaces
                join variant in context.Set<ItemVariant>().AsNoTracking() on daily.VariantIdentifier equals variant.Identifier
                where variant.GameIdentifier == gameIdentifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                select new
                {
                    variant,
                    item,
                    Close = daily.ClosePrice!.Value,
                    Current = reference.Price!.Value,
                    reference.CalculatedAtUtc,
                };

            var filtered = isGainer ? source.Where(candidate => candidate.Current > candidate.Close) : source.Where(candidate => candidate.Current < candidate.Close);
            var ordered = isGainer
                ? filtered.OrderByDescending(candidate => (candidate.Current - candidate.Close) / candidate.Close)
                : filtered.OrderBy(candidate => (candidate.Current - candidate.Close) / candidate.Close);

            return ordered
                .Take(MoversListSize)
                .Select(candidate => new UpdatePageMoverRow
                {
                    IsGainer = isGainer,
                    VariantIdentifier = candidate.variant.Identifier,
                    ItemName = candidate.item.Name,
                    ItemSlug = candidate.item.Slug,
                    VariantLabel = candidate.variant.Label,
                    VariantSlug = candidate.variant.Slug,
                    ClosePrice = candidate.Close,
                    CurrentPrice = candidate.Current,
                    CalculatedAtUtc = candidate.CalculatedAtUtc,
                    ImageSourceUrl = candidate.item.ImageSourceUrl,

                    // A case is an item too, but its page is the page of the container.
                    UrlPath = ServedPages(PageType.Item).Where(page => page.EntityIdentifier == candidate.item.Identifier).Select(page => page.UrlPath).FirstOrDefault()
                        ?? ServedPages(PageType.Container)
                            .Where(page => context.Set<Container>().Any(container => container.Identifier == page.EntityIdentifier && container.ItemIdentifier == candidate.item.Identifier))
                            .Select(page => page.UrlPath)
                            .FirstOrDefault(),
                });
        }

        List<UpdatePageMoverRow> rows = await Candidates(true).Concat(Candidates(false)).ToListAsync(cancellationToken);

        List<UpdatePageMoverReadModel> Build(bool isGainer)
        {
            IEnumerable<UpdatePageMoverReadModel> models = rows
                .Where(mover => mover.IsGainer == isGainer)
                .Select(mover => new UpdatePageMoverReadModel(
                    mover.VariantIdentifier,
                    mover.ItemName,
                    mover.ItemSlug,
                    mover.VariantLabel,
                    mover.VariantSlug,
                    mover.ClosePrice,
                    new PriceReadModel(mover.CurrentPrice, ReferenceCurrencyCode, null, null, AsUtc(mover.CalculatedAtUtc)),
                    ChangePercent(mover.ClosePrice, mover.CurrentPrice)!.Value)
                {
                    UrlPath = mover.UrlPath,
                    ImageSourceUrl = mover.ImageSourceUrl,
                });

            return (isGainer ? models.OrderByDescending(model => model.ChangePercent) : models.OrderBy(model => model.ChangePercent)).ToList();
        }

        return (Build(true), Build(false));
    }

    /// <summary>The change from <paramref name="from"/> to <paramref name="to"/> in percent, 4 decimals, half away from zero.</summary>
    private static decimal? ChangePercent(decimal? from, decimal? to) =>
        from is { } start && to is { } end && start > 0
            ? Math.Round((end - start) / start * 100m, 4, MidpointRounding.AwayFromZero)
            : null;

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? AsUtcOrNull(DateTime? value) => value is { } present ? AsUtc(present) : null;
}
