using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>The 24 hour rows of <c>movers_snapshots</c> whose item or case has a page.</summary>
internal sealed class PriceMoveReader(VirtualEconomyIndexDbContext context, IOptions<PriceNewsOptions> options) : IPriceMoveReader
{
    private const string Dollar = "USD";

    public async Task<IReadOnlyList<PriceMove>> ReadAsync(DateTime calculatedSinceUtc, CancellationToken cancellationToken)
    {
        var rows = await (
                from mover in context.Set<MoversSnapshot>().AsNoTracking()
                where mover.WindowKey == MoversWindowKeys.Hours24 && mover.CalculatedAtUtc >= calculatedSinceUtc
                join game in context.Set<Game>().AsNoTracking() on mover.GameIdentifier equals game.Identifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on mover.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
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
                select new
                {
                    GameSlug = game.Slug,
                    GameName = game.Name,
                    CurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault(),
                    mover.Direction,
                    mover.VariantIdentifier,
                    ItemName = item.Name,
                    variant.Label,
                    HasOtherVersions = context.Set<ItemVariant>().Any(other => other.ItemIdentifier == item.Identifier && other.Identifier != variant.Identifier),
                    PagePath = containerPage.UrlPath ?? itemPage.UrlPath,
                    mover.Price,
                    mover.ChangePercent,
                })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return [.. rows
            .Where(row => Math.Abs(row.ChangePercent) >= options.Value.MinimumChangePercent && Math.Abs(row.ChangePercent) <= options.Value.MaximumChangePercent)
            .DistinctBy(row => row.PagePath)
            .Select(row => new PriceMove(
                row.GameSlug,
                row.GameName,
                row.CurrencyCode ?? Dollar,
                row.Direction,
                row.VariantIdentifier,
                row.HasOtherVersions ? $"{row.ItemName} ({row.Label})" : row.ItemName,
                row.PagePath!,
                row.Price,
                row.ChangePercent))];
    }
}
