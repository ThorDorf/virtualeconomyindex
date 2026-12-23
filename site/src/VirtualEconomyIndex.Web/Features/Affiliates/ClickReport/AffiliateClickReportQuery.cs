using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>Counts the outbound clicks of one month in Coordinated Universal Time, per marketplace.</summary>
public sealed class AffiliateClickReportQuery(VirtualEconomyIndexDbContext context)
{
    private const string UnknownCountry = "Unknown";

    /// <summary>The marketplaces with at least one click in the month of <paramref name="month"/>, ordered by slug; only one when <paramref name="marketplaceSlug"/> is given.</summary>
    public async Task<IReadOnlyList<AffiliateClickReportMarketplace>> GetAsync(DateOnly month, string? marketplaceSlug, CancellationToken cancellationToken)
    {
        var marketplaces = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplaceSlug == null || marketplace.Slug == marketplaceSlug)
            .ToDictionaryAsync(marketplace => marketplace.Identifier, marketplace => marketplace.Slug, cancellationToken);
        var identifiers = marketplaces.Keys.ToList();
        var clicks = ClicksInMonth(context, month).Where(click => marketplaceSlug == null || identifiers.Contains(click.MarketplaceIdentifier));

        var groups = await clicks
            .GroupBy(click => new { click.MarketplaceIdentifier, click.IsAffiliateLink, click.Placement, click.PageType, click.CountryCode, click.DeviceClass })
            .Select(group => new { group.Key, Clicks = group.Count() })
            .ToListAsync(cancellationToken);
        var visitorsPerDay = await clicks
            .GroupBy(click => new { click.MarketplaceIdentifier, click.ClickedAtUtc.Date })
            .Select(group => new { group.Key.MarketplaceIdentifier, Visitors = group.Select(click => click.AddressHash).Distinct().Count() })
            .ToListAsync(cancellationToken);

        return groups
            .GroupBy(group => group.Key.MarketplaceIdentifier)
            .Select(marketplace => new AffiliateClickReportMarketplace(
                marketplaces[marketplace.Key],
                marketplace.Sum(group => group.Clicks),
                visitorsPerDay.Where(day => day.MarketplaceIdentifier == marketplace.Key).Sum(day => day.Visitors),
                [
                    .. CountBy("is_affiliate_link", marketplace, group => group.Key.IsAffiliateLink ? "true" : "false", group => group.Clicks),
                    .. CountBy("placement", marketplace, group => group.Key.Placement, group => group.Clicks),
                    .. CountBy("page_type", marketplace, group => group.Key.PageType, group => group.Clicks),
                    .. CountBy("country_code", marketplace, group => group.Key.CountryCode ?? UnknownCountry, group => group.Clicks),
                    .. CountBy("device_class", marketplace, group => group.Key.DeviceClass.ToString(), group => group.Clicks),
                ]))
            .OrderBy(marketplace => marketplace.MarketplaceSlug, StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<AffiliateClickReportRow> CountBy<TGroup>(string dimension, IEnumerable<TGroup> groups, Func<TGroup, string> value, Func<TGroup, int> clicks)
    {
        return groups
            .GroupBy(value, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new AffiliateClickReportRow(dimension, group.Key, group.Sum(clicks)));
    }

    /// <summary>The clicks from the first day of the month at 00:00 up to, not including, the first day of the next month.</summary>
    internal static IQueryable<AffiliateClick> ClicksInMonth(VirtualEconomyIndexDbContext context, DateOnly month)
    {
        var from = new DateTime(month.Year, month.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var until = from.AddMonths(1);
        return context.Set<AffiliateClick>().AsNoTracking().Where(click => click.ClickedAtUtc >= from && click.ClickedAtUtc < until);
    }
}
