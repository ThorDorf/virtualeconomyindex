using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>The number of clicks one marketplace received in a month, for the revenue report and partner conversations.</summary>
public sealed class AffiliateClickSummary(VirtualEconomyIndexDbContext context)
{
    /// <summary>The clicks in the month of <paramref name="month"/> in Coordinated Universal Time; 0 for an unknown slug.</summary>
    public Task<int> GetMonthlyClicksAsync(string marketplaceSlug, DateOnly month, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marketplaceSlug);

        return AffiliateClickReportQuery.ClicksInMonth(context, month)
            .CountAsync(
                click => context.Set<Marketplace>().Any(marketplace => marketplace.Identifier == click.MarketplaceIdentifier && marketplace.Slug == marketplaceSlug),
                cancellationToken);
    }
}
