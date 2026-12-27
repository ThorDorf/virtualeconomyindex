#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads only what the answers hold, and keeps nothing in memory: the answers themselves are cached. A list takes three
/// statements, an item two and the closes one.
/// </summary>
internal sealed class PublicPriceQuery(VirtualEconomyIndexDbContext context, IOptions<FreshnessOptions> freshnessOptions, TimeProvider timeProvider) : IPublicPriceQuery
{
    public async Task<PublicPriceListReadModel> GetItemsAsync(string gameSlug, PagedRequest page, int minimumMarketplaces, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(page);

        var items = ServedItems(gameSlug);
        var totalCount = await items.CountAsync(cancellationToken);
        var rows = page.Offset >= totalCount
            ? []
            : await items.OrderBy(item => item.Identifier).Skip(page.Offset).Take(page.PageSize).ToListAsync(cancellationToken);
        var defaultVariants = rows.Select(row => row.DefaultVariantIdentifier).OfType<int>().ToList();
        var versions = (await ReadVersionsAsync(variant => defaultVariants.Contains(variant.Identifier), minimumMarketplaces, cancellationToken)).ToLookup(version => version.ItemIdentifier, version => version.Version);
        return new PublicPriceListReadModel(
            rows.Select(row => new PublicItemReadModel(row.Slug, row.Name, row.PagePath!, versions[row.Identifier].ToList())).ToList(),
            totalCount);
    }

    public async Task<PublicItemReadModel?> GetItemAsync(string gameSlug, string itemSlug, int minimumMarketplaces, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(itemSlug);

        var row = await ServedItems(gameSlug).Where(item => item.Slug == itemSlug).SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var versions = await ReadVersionsAsync(variant => variant.ItemIdentifier == row.Identifier, minimumMarketplaces, cancellationToken);
        return new PublicItemReadModel(row.Slug, row.Name, row.PagePath!, versions.Select(version => version.Version).ToList());
    }

    public async Task<IReadOnlyList<PublicCloseReadModel>> GetClosesAsync(
        int variantIdentifier,
        DateOnly firstDay,
        DateOnly lastDay,
        int minimumMarketplaces,
        CancellationToken cancellationToken)
    {
        // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
        var rows = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => daily.VariantIdentifier == variantIdentifier
                && daily.PriceDate >= firstDay
                && daily.PriceDate <= lastDay
                && daily.HistoryBasis == HistoryBasis.Archive
                && daily.MarketplaceCount >= minimumMarketplaces
                && daily.ClosePrice != null)
            .OrderBy(daily => daily.PriceDate)
            .Select(daily => new { daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day, Close = daily.ClosePrice!.Value })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new PublicCloseReadModel(new DateOnly(row.Year, row.Month, row.Day), row.Close)).ToList();
    }

    public async Task<IReadOnlyList<NamedPriceReadModel>> GetNamedPricesAsync(
        string gameSlug,
        int afterVariantIdentifier,
        int count,
        int minimumMarketplaces,
        CancellationToken cancellationToken)
    {
        var expiredBeforeUtc = ExpiredBeforeUtc();
        var rows = await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on variant.GameIdentifier equals game.Identifier
                join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
                where game.Slug == gameSlug && game.IsReleased && game.NativeCurrencyIdentifier == null
                    && variant.Identifier > afterVariantIdentifier && variant.MarketHashName != null
                    && price.Price != null && price.LowestPrice != null && price.MarketplaceCount >= minimumMarketplaces
                    && context.Set<MarketplaceListingSummary>().Any(summary =>
                        summary.VariantIdentifier == variant.Identifier
                        && summary.MarketplaceIdentifier == price.LowestMarketplaceIdentifier
                        && summary.LastSeenAtUtc >= expiredBeforeUtc)
                orderby variant.Identifier
                select new { variant.Identifier, variant.MarketHashName, price.Price, price.CalculatedAtUtc, price.MarketplaceCount })
            .Take(count)
            .ToListAsync(cancellationToken);
        return rows
            .Select(row => new NamedPriceReadModel(row.Identifier, row.MarketHashName!, row.Price!.Value, DateTime.SpecifyKind(row.CalculatedAtUtc, DateTimeKind.Utc), row.MarketplaceCount))
            .ToList();
    }

    /// <summary>The rule of the item page: a price is current while the cheapest marketplace has been read recently enough.</summary>
    private DateTime ExpiredBeforeUtc() => timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.Value.ExpiredAfterMinutes);

    /// <summary>The items of a released dollar game with a served page: the case page for a case, otherwise the item page.</summary>
    private IQueryable<PublicItemRow> ServedItems(string gameSlug)
    {
        var served = context.Set<PageIndexState>().AsNoTracking().Where(state => state.State != IndexState.Hidden);
        var rows =
            from item in context.Set<Item>().AsNoTracking()
            join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
            where game.Slug == gameSlug && game.IsReleased && game.NativeCurrencyIdentifier == null && item.DefaultVariantIdentifier != null
            select new PublicItemRow
            {
                Identifier = item.Identifier,
                Slug = item.Slug,
                Name = item.Name,
                DefaultVariantIdentifier = item.DefaultVariantIdentifier,
                PagePath = context.Set<Container>()
                    .Where(container => container.ItemIdentifier == item.Identifier)
                    .SelectMany(container => served.Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier))
                    .OrderBy(state => state.Identifier)
                    .Select(state => state.UrlPath)
                    .FirstOrDefault()
                    ?? served
                        .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier)
                        .OrderBy(state => state.Identifier)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault(),
            };
        return rows.Where(row => row.PagePath != null);
    }

    private async Task<List<(int ItemIdentifier, PublicVersionReadModel Version)>> ReadVersionsAsync(
        System.Linq.Expressions.Expression<Func<ItemVariant, bool>> filter,
        int minimumMarketplaces,
        CancellationToken cancellationToken)
    {
        var expiredBeforeUtc = ExpiredBeforeUtc();
        var rows = await (
                from variant in context.Set<ItemVariant>().AsNoTracking().Where(filter)
                join price in context.Set<ReferencePrice>().AsNoTracking().Where(price => price.Price != null && price.MarketplaceCount >= minimumMarketplaces)
                    on variant.Identifier equals price.VariantIdentifier into prices
                from price in prices.DefaultIfEmpty()
                orderby variant.SortOrder, variant.Identifier
                select new
                {
                    variant.ItemIdentifier,
                    variant.Identifier,
                    variant.Slug,
                    variant.Label,
                    price!.Price,
                    CalculatedAtUtc = (DateTime?)price.CalculatedAtUtc,
                    MarketplaceCount = (int?)price.MarketplaceCount,
                    IsCurrent = price.LowestPrice != null && context.Set<MarketplaceListingSummary>().Any(summary =>
                        summary.VariantIdentifier == variant.Identifier
                        && summary.MarketplaceIdentifier == price.LowestMarketplaceIdentifier
                        && summary.LastSeenAtUtc >= expiredBeforeUtc),
                })
            .ToListAsync(cancellationToken);
        return rows
            .Select(row => (row.ItemIdentifier, new PublicVersionReadModel(
                row.Identifier,
                row.Slug,
                row.Label,
                row.Price,
                row.IsCurrent,
                row.CalculatedAtUtc is { } calculated ? DateTime.SpecifyKind(calculated, DateTimeKind.Utc) : null,
                row.MarketplaceCount ?? 0)))
            .ToList();
    }

    private sealed class PublicItemRow
    {
        public int Identifier { get; init; }

        public required string Slug { get; init; }

        public required string Name { get; init; }

        public int? DefaultVariantIdentifier { get; init; }

        public string? PagePath { get; init; }
    }
}
