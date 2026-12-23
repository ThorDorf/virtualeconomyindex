using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

internal sealed class KnownItemReader(VirtualEconomyIndexDbContext context) : IKnownItemReader
{
    private const string Dollar = "USD";

    public async Task<IReadOnlyList<KnownItem>> ReadAsync(string gameSlug, IReadOnlyCollection<string> names, DateTime calculatedSinceUtc, CancellationToken cancellationToken)
    {
        var rows = await (
                from game in context.Set<Game>().AsNoTracking()
                where game.Slug == gameSlug && game.IsReleased
                join item in context.Set<Item>().AsNoTracking() on game.Identifier equals item.GameIdentifier
                where names.Contains(item.Name)
                join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals price.VariantIdentifier
                where price.Price > 0 && price.CalculatedAtUtc >= calculatedSinceUtc
                from itemPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                from container in context.Set<Container>().AsNoTracking()
                    .Where(candidate => candidate.ItemIdentifier == item.Identifier)
                    .DefaultIfEmpty()
                from containerPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                where itemPage.UrlPath != null || containerPage.UrlPath != null
                orderby item.Name
                select new
                {
                    CurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault(),
                    price.VariantIdentifier,
                    item.Name,
                    PagePath = containerPage.UrlPath ?? itemPage.UrlPath,
                    price.Price,
                    item.ImageSourceUrl,
                })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return [.. rows.DistinctBy(row => row.Name).Select(row => new KnownItem(gameSlug, row.CurrencyCode ?? Dollar, row.VariantIdentifier, row.Name, row.PagePath!, row.Price!.Value, row.ImageSourceUrl))];
    }
}
