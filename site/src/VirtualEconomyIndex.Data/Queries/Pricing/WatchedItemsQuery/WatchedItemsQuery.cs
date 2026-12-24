#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>At most 6 statements, whatever the length of the list: item pages, case pages, versions, currencies, prices and daily closes.</summary>
internal sealed class WatchedItemsQuery(VirtualEconomyIndexDbContext context, IOptions<FreshnessOptions> freshnessOptions, TimeProvider timeProvider) : IWatchedItemsQuery
{
    /// <summary>The slashes of <c>/game/items/item/</c>; the address of a version has one more.</summary>
    private const int PagePathSlashes = 4;

    private static readonly string DefaultCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<IReadOnlyList<WatchedItemReadModel>> GetAsync(
        IReadOnlyList<WatchedItemRequest> requests,
        int historyDays,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentOutOfRangeException.ThrowIfLessThan(historyDays, 1);

        var addresses = requests.Select(request => (Request: request, Address: Split(request.Path))).ToList();
        var pages = await ReadPagesAsync(addresses.Select(entry => entry.Address.PagePath).Distinct().ToList(), cancellationToken);
        if (pages.Count == 0)
        {
            return [];
        }

        var itemIdentifiers = pages.Values.Select(page => page.ItemIdentifier).Distinct().ToList();
        var variants = (await context.Set<ItemVariant>()
                .AsNoTracking()
                .Where(variant => itemIdentifiers.Contains(variant.ItemIdentifier))
                .Select(variant => new { variant.Identifier, variant.ItemIdentifier, variant.Slug, variant.Label })
                .ToListAsync(cancellationToken))
            .ToLookup(variant => variant.ItemIdentifier);

        var watched = new List<(WatchedItemRequest Request, WatchedPageRow Page, string? VersionSlug, int? VariantIdentifier, string? VersionLabel, string? AliasPath)>();
        foreach (var (request, address) in addresses)
        {
            if (!pages.TryGetValue(address.PagePath, out var page))
            {
                continue;
            }

            var versions = variants[page.ItemIdentifier].ToList();
            var shown = versions.Find(version => address.VersionSlug is null
                ? version.Identifier == page.DefaultVariantIdentifier
                : version.Slug == address.VersionSlug);
            if (shown is null && address.VersionSlug is not null)
            {
                continue;
            }

            watched.Add((request, page, address.VersionSlug, shown?.Identifier, versions.Count > 1 ? shown?.Label : null, AliasOf(address, shown is not null && shown.Identifier == page.DefaultVariantIdentifier ? shown.Slug : null)));
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var variantIdentifiers = watched.Select(entry => entry.VariantIdentifier).OfType<int>().Distinct().ToList();
        var currencies = await ReadCurrenciesAsync(pages.Values, cancellationToken);

        // The rule of the item page: a price is current while the cheapest marketplace has been read recently enough.
        var expiredBeforeUtc = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.Value.ExpiredAfterMinutes);
        var prices = await context.Set<ReferencePrice>()
            .AsNoTracking()
            .Where(price => variantIdentifiers.Contains(price.VariantIdentifier) && price.Price != null)
            .Select(price => new
            {
                price.VariantIdentifier,
                price.Price,
                price.CalculatedAtUtc,
                price.ChangePercent24Hours,
                IsCurrent = price.LowestPrice != null && context.Set<MarketplaceListingSummary>().Any(summary =>
                    summary.VariantIdentifier == price.VariantIdentifier
                    && summary.MarketplaceIdentifier == price.LowestMarketplaceIdentifier
                    && summary.LastSeenAtUtc >= expiredBeforeUtc),
            })
            .ToDictionaryAsync(price => price.VariantIdentifier, cancellationToken);
        var firstDay = today.AddDays(-historyDays);
        var closes = await ReadClosesAsync(
            variantIdentifiers,
            firstDay,
            requests.Select(request => request.AddedOn).Where(day => day < firstDay).Distinct().ToList(),
            cancellationToken);

        return watched
            .Select(entry =>
            {
                var price = entry.VariantIdentifier is { } identifier ? prices.GetValueOrDefault(identifier) : null;
                var ownCloses = entry.VariantIdentifier is { } closeIdentifier ? closes[closeIdentifier].ToList() : [];
                return new WatchedItemReadModel(
                    entry.Request.Path,
                    entry.Request.AddedOn,
                    entry.Page.PagePath,
                    entry.VersionSlug,
                    entry.AliasPath,
                    entry.Page.GameSlug,
                    entry.Page.ItemIdentifier,
                    entry.VariantIdentifier,
                    entry.Page.ItemName,
                    entry.VersionLabel,
                    entry.Page.ImageSourceUrl,
                    entry.Page.NativeCurrencyIdentifier is { } currency ? currencies[currency] : DefaultCurrencyCode,
                    price?.Price,
                    price?.IsCurrent ?? false,
                    price is null ? null : DateTime.SpecifyKind(price.CalculatedAtUtc, DateTimeKind.Utc),
                    price is { IsCurrent: true } ? price.ChangePercent24Hours : null,
                    entry.Request.AddedOn < today ? ownCloses.Find(close => close.Date == entry.Request.AddedOn)?.Value : null,
                    ownCloses.Where(close => close.Date >= firstDay && close.Date < today).ToList())
                {
                    GameName = entry.Page.GameName,
                };
            })
            .ToList();
    }

    /// <summary>Splits the address of a version into the page of its item and the version; any other address is a page.</summary>
    private static (string PagePath, string? VersionSlug) Split(string path)
    {
        if (path.Count(character => character == '/') != PagePathSlashes + 1 || !path.EndsWith('/'))
        {
            return (path, null);
        }

        var versionStart = path.LastIndexOf('/', path.Length - 2) + 1;
        return (path[..versionStart], path[versionStart..^1]);
    }

    private static string? AliasOf((string PagePath, string? VersionSlug) address, string? defaultVersionSlug) =>
        defaultVersionSlug is null ? null : address.VersionSlug is null ? address.PagePath + defaultVersionSlug + "/" : address.PagePath;

    private async Task<Dictionary<string, WatchedPageRow>> ReadPagesAsync(List<string> paths, CancellationToken cancellationToken)
    {
        var served = context.Set<PageIndexState>().AsNoTracking().Where(state => paths.Contains(state.UrlPath) && state.State != IndexState.Hidden);
        var games = context.Set<Game>().AsNoTracking().Where(game => game.IsReleased);
        var items = context.Set<Item>().AsNoTracking();

        var itemPages = await (
                from state in served
                where state.PageType == PageType.Item
                join item in items on state.EntityIdentifier equals (int?)item.Identifier
                join game in games on item.GameIdentifier equals game.Identifier
                select new WatchedPageRow
                {
                    PagePath = state.UrlPath,
                    GameSlug = game.Slug,
                    GameName = game.Name,
                    NativeCurrencyIdentifier = game.NativeCurrencyIdentifier,
                    ItemIdentifier = item.Identifier,
                    DefaultVariantIdentifier = item.DefaultVariantIdentifier,
                    ItemName = item.Name,
                    ImageSourceUrl = item.ImageSourceUrl,
                })
            .ToListAsync(cancellationToken);
        var casePages = await (
                from state in served
                where state.PageType == PageType.Container
                join container in context.Set<Container>().AsNoTracking() on state.EntityIdentifier equals (int?)container.Identifier
                join item in items on container.ItemIdentifier equals item.Identifier
                join game in games on item.GameIdentifier equals game.Identifier
                select new WatchedPageRow
                {
                    PagePath = state.UrlPath,
                    GameSlug = game.Slug,
                    GameName = game.Name,
                    NativeCurrencyIdentifier = game.NativeCurrencyIdentifier,
                    ItemIdentifier = item.Identifier,
                    DefaultVariantIdentifier = item.DefaultVariantIdentifier,
                    ItemName = item.Name,
                    ImageSourceUrl = item.ImageSourceUrl,
                })
            .ToListAsync(cancellationToken);
        return itemPages.Concat(casePages).ToDictionary(page => page.PagePath, StringComparer.Ordinal);
    }

    private async Task<Dictionary<short, string>> ReadCurrenciesAsync(IEnumerable<WatchedPageRow> pages, CancellationToken cancellationToken)
    {
        var identifiers = pages.Select(page => page.NativeCurrencyIdentifier).OfType<short>().Distinct().ToList();
        return identifiers.Count == 0
            ? []
            : await context.Set<Currency>()
                .AsNoTracking()
                .Where(currency => identifiers.Contains(currency.Identifier))
                .ToDictionaryAsync(currency => currency.Identifier, currency => currency.Code, cancellationToken);
    }

    private async Task<ILookup<int, SparklinePointReadModel>> ReadClosesAsync(
        List<int> variantIdentifiers,
        DateOnly firstDay,
        List<DateOnly> earlierDays,
        CancellationToken cancellationToken)
    {
        // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
        var rows = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && (daily.PriceDate >= firstDay || earlierDays.Contains(daily.PriceDate))
                && daily.ClosePrice > 0)
            .OrderBy(daily => daily.VariantIdentifier)
            .ThenBy(daily => daily.PriceDate)
            .Select(daily => new { daily.VariantIdentifier, daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day, Price = daily.ClosePrice!.Value })
            .ToListAsync(cancellationToken);
        return rows.ToLookup(row => row.VariantIdentifier, row => new SparklinePointReadModel(new DateOnly(row.Year, row.Month, row.Day), row.Price));
    }
}
