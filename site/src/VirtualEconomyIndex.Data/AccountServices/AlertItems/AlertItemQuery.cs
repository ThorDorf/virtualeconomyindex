using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.AccountServices.AlertItems;

/// <summary>The one query behind the alert pages and the alert evaluation, so both name an item and read its price the same way.</summary>
public static class AlertItemQuery
{
    public static IQueryable<AlertItem> Build(VirtualEconomyIndexDbContext context, IReadOnlyCollection<int> variantIdentifiers)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(variantIdentifiers);

        var dollar = CurrencyCode.UnitedStatesDollar.Value;
        return
            from variant in context.Set<ItemVariant>().AsNoTracking()
            where variantIdentifiers.Contains(variant.Identifier)
            join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
            join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
            where game.IsReleased
            join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier into prices
            from price in prices.DefaultIfEmpty()
            select new AlertItem
            {
                VariantIdentifier = variant.Identifier,
                GameSlug = game.Slug,
                ItemName = item.Name,
                ItemSlug = item.Slug,
                VariantLabel = variant.Label,
                VariantSlug = variant.Slug,
                MarketHashName = variant.MarketHashName,
                ImageSourceUrl = item.ImageSourceUrl,
                IsDefaultVariant = item.DefaultVariantIdentifier == variant.Identifier,
                HasOtherVariants = context.Set<ItemVariant>().Any(other => other.ItemIdentifier == item.Identifier && other.Identifier != variant.Identifier),
                IsContainer = context.Set<Container>().Any(container => container.ItemIdentifier == item.Identifier),
                CurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault() ?? dollar,
                ReferencePrice = price.Price,
                ReferencePriceAtUtc = (DateTime?)price.CalculatedAtUtc,
                LowestAsk = price.LowestPrice,
                ChangePercent24Hours = price.ChangePercent24Hours,
                ChangePercent7Days = price.ChangePercent7Days,
            };
    }
}
