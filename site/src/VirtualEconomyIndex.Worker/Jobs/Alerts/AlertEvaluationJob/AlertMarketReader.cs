using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>Reads the current prices of the watched versions in two statements per batch.</summary>
internal sealed class AlertMarketReader(VirtualEconomyIndexDbContext context)
{
    public async Task<IReadOnlyDictionary<int, AlertMarketState>> ReadAsync(IReadOnlyCollection<int> variantIdentifiers, DateTime askSeenAfterUtc, CancellationToken cancellationToken)
    {
        var asks = await (
                from summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                where variantIdentifiers.Contains(summary.VariantIdentifier) && summary.LowestPrice > 0 && summary.LastSeenAtUtc >= askSeenAfterUtc
                join marketplace in context.Set<Marketplace>().AsNoTracking() on summary.MarketplaceIdentifier equals marketplace.Identifier
                join reference in context.Set<ReferencePrice>().AsNoTracking() on summary.VariantIdentifier equals reference.VariantIdentifier

                // Below the lowest accepted price stand only listings that the typical price rejects as out of line.
                where marketplace.IsEnabled && marketplace.IsDisplayed && marketplace.IncludesInReferencePrice
                    && (summary.Quantity == null || summary.Quantity > 0)
                    && summary.LowestPrice >= reference.LowestPrice
                select new { summary.VariantIdentifier, Ask = new AlertAsk(marketplace.Identifier, marketplace.Name, summary.LowestPrice!.Value, summary.LastSeenAtUtc) })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var asksByVariant = asks.ToLookup(row => row.VariantIdentifier, row => row.Ask);

        var rows = await AlertItemQuery.Build(context, variantIdentifiers).ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows.ToDictionary(row => row.VariantIdentifier, row => new AlertMarketState(
            row.DisplayName,
            row.Path,
            row.CurrencyCode,
            row.ReferencePrice,
            row.ReferencePriceAtUtc,
            row.ChangePercent24Hours,
            row.ChangePercent7Days,
            [.. asksByVariant[row.VariantIdentifier]],
            ItemDrawing.RealPicture(row.ImageSourceUrl)));
    }
}
