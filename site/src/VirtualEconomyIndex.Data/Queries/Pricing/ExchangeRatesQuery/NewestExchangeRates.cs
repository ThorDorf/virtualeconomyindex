using VirtualEconomyIndex.Domain.Pricing;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The newest rate of each currency.</summary>
public static class NewestExchangeRates
{
    /// <summary>
    /// Joins the rates with the newest date of each currency, read once from the primary key. The table holds every day since
    /// 1999: a comparison of each row with the other rows of its currency takes minutes on it, and held up every price job.
    /// </summary>
    public static IQueryable<ExchangeRate> NewestOfEachCurrency(this IQueryable<ExchangeRate> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        return rates.Join(
            rates.GroupBy(rate => rate.CurrencyIdentifier).Select(group => new { CurrencyIdentifier = group.Key, RateDate = group.Max(rate => rate.RateDate) }),
            rate => new { rate.CurrencyIdentifier, rate.RateDate },
            newest => newest,
            (rate, _) => rate);
    }
}
