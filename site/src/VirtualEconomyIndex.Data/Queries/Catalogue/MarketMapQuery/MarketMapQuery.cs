using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the market map in at most 3 statements: the game (cached on its own, because the tags need its identifier), the items by listed value, then the daily closes
/// around 90 and 365 days ago by primary key. The shorter changes are columns of <c>reference_prices</c>.
/// </summary>
internal sealed class MarketMapQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IMarketMapQuery
{
    /// <summary>A day without a price is replaced by the nearest earlier close, at most this many days older.</summary>
    internal const int MaximumGapDays = 7;

    private const string CacheKeyPrefix = "MarketMap";
    private const string GameCacheKeyPrefix = "MarketMapGame";
    private const int QuarterDays = 90;
    private const int YearDays = 365;
    private const int PercentDecimals = 4;
    private const decimal Hundred = 100m;

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<IReadOnlyList<MarketMapItemReadModel>> GetAsync(string gameSlug, int maximumItemCount, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumItemCount);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new ItemListGameReadModel(candidate.Identifier, candidate.Slug, candidate.Name, candidate.ShortName))
                .FirstOrDefaultAsync(token),
            cancellationToken);
        if (game is null)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameSlug}:{maximumItemCount}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, maximumItemCount, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<MarketMapItemReadModel>?> ReadAsync(short gameIdentifier, int maximumItemCount, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                from itemPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                from container in context.Set<Container>().AsNoTracking()
                    .Where(candidate => candidate.ItemIdentifier == item.Identifier)
                    .DefaultIfEmpty()
                from containerPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                where item.GameIdentifier == gameIdentifier
                    && referencePrice.Price != null
                    && referencePrice.ListedValue > 0
                    && (itemPage.UrlPath != null || containerPage.UrlPath != null)
                orderby referencePrice.ListedValue descending, item.Identifier
                select new
                {
                    item.Name,
                    PagePath = containerPage.UrlPath ?? itemPage.UrlPath,
                    item.ImageFileName,
                    item.ImageSourceUrl,
                    CategoryName = item.Category!.Name,
                    CategoryPath = item.Category!.Path,
                    RarityColourHex = item.Rarity!.ColourHex,
                    referencePrice.VariantIdentifier,
                    VersionLabel = item.Variants.Where(variant => variant.Identifier == item.DefaultVariantIdentifier).Select(variant => variant.Label).FirstOrDefault(),
                    Price = referencePrice.Price!.Value,
                    referencePrice.CalculatedAtUtc,
                    referencePrice.ListedValue,
                    referencePrice.ChangePercent7Days,
                    referencePrice.ChangePercent30Days,
                })
            .Take(maximumItemCount)
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var quarterDate = today.AddDays(-QuarterDays);
        var quarterFirstDate = quarterDate.AddDays(-MaximumGapDays);
        var yearDate = today.AddDays(-YearDays);
        var yearFirstDate = yearDate.AddDays(-MaximumGapDays);
        var variantIdentifiers = rows.Select(row => row.VariantIdentifier).ToList();

        // The provider cannot read a DATE column into DateOnly in a projection, so the statement compares the date.
        var closes = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && daily.ClosePrice > 0
                && ((daily.PriceDate >= quarterFirstDate && daily.PriceDate <= quarterDate)
                    || (daily.PriceDate >= yearFirstDate && daily.PriceDate <= yearDate)))
            .OrderByDescending(daily => daily.PriceDate)
            .Select(daily => new { daily.VariantIdentifier, IsQuarter = daily.PriceDate >= quarterFirstDate, Price = daily.ClosePrice!.Value })
            .ToListAsync(cancellationToken);

        // The first close of a group is the newest one.
        var closesByVariant = closes.ToLookup(close => (close.VariantIdentifier, close.IsQuarter), close => (decimal?)close.Price);
        decimal? Change(int variantIdentifier, decimal price, bool isQuarter) =>
            closesByVariant[(variantIdentifier, isQuarter)].FirstOrDefault() is { } earlier
                ? Math.Round((price - earlier) / earlier * Hundred, PercentDecimals, MidpointRounding.AwayFromZero)
                : null;

        return rows
            .Select(row => new MarketMapItemReadModel(
                row.Name,
                row.PagePath!,
                row.ImageFileName,
                row.ImageSourceUrl,
                row.CategoryName,
                row.RarityColourHex,
                new PriceReadModel(row.Price, ReferenceCurrencyCode, null, null, DateTime.SpecifyKind(row.CalculatedAtUtc, DateTimeKind.Utc)),
                row.ListedValue,
                row.ChangePercent7Days,
                row.ChangePercent30Days,
                Change(row.VariantIdentifier, row.Price, isQuarter: true),
                Change(row.VariantIdentifier, row.Price, isQuarter: false),
                row.CategoryPath,
                row.VersionLabel))
            .ToList();
    }
}
