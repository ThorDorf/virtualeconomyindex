using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

internal sealed class PricedItemReader(VirtualEconomyIndexDbContext context) : IPricedItemReader
{
    private const string Dollar = "USD";

    public async Task<PricedItem?> ReadAsync(PriceIdeaItemOptions item, int minimumOffers, DateTime calculatedSinceUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        var (name, part, label) = (item.Name, item.DearestContaining, item.Variant);
        var row = await (
                from game in context.Set<Game>().AsNoTracking()
                where game.Slug == item.Game && game.IsReleased
                join entry in context.Set<Item>().AsNoTracking() on game.Identifier equals entry.GameIdentifier
                where part == string.Empty ? entry.Name == name : entry.Name.Contains(part)
                join variant in context.Set<ItemVariant>().AsNoTracking() on entry.Identifier equals variant.ItemIdentifier
                where label == string.Empty ? variant.Identifier == entry.DefaultVariantIdentifier : variant.Label == label
                join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
                where price.Price > 0 && price.CalculatedAtUtc >= calculatedSinceUtc && price.TotalQuantity >= minimumOffers
                join page in context.Set<PageIndexState>().AsNoTracking() on entry.Identifier equals page.EntityIdentifier
                where page.PageType == PageType.Item && page.State != IndexState.Hidden
                orderby price.Price descending, page.UrlPath.Length
                select new
                {
                    entry.Name,
                    page.UrlPath,
                    price.VariantIdentifier,
                    VariantSlug = variant.Slug,
                    price.Price,
                    CurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault(),
                    entry.ImageSourceUrl,
                })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            return null;
        }

        // The page of the item shows its main version; a post about another one leads to the price it names.
        var path = label.Length == 0 ? row.UrlPath : $"{row.UrlPath}{row.VariantSlug}/";
        return new PricedItem(row.Name, path, row.VariantIdentifier, row.Price!.Value, row.CurrencyCode ?? Dollar, row.ImageSourceUrl);
    }
}
