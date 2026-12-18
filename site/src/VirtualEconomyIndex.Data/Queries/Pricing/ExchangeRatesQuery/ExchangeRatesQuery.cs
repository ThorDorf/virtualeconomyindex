using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

internal sealed class ExchangeRatesQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IExchangeRatesQuery
{
    /// <summary>The source name of the dollar itself, which is not imported (DATA-7).</summary>
    private const string BaseCurrencySourceName = "BaseCurrency";

    private const string CacheKey = "ExchangeRates";

    public async Task<ExchangeRatesReadModel> GetAsync(CancellationToken cancellationToken)
    {
        var rates = await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.Editorial,
            [CacheTags.ExchangeRates],
            token => ReadAsync(token),
            cancellationToken);

        return rates ?? throw new InvalidOperationException("The exchange rates read model is never null.");
    }

    private async Task<ExchangeRatesReadModel?> ReadAsync(CancellationToken cancellationToken)
    {
        var unitedStatesDollarCode = CurrencyCode.UnitedStatesDollar.Value;

        // Statement 1: the currencies, the dollar kept even when it is not selectable, in the output order.
        var currencies = await context.Set<Currency>()
            .AsNoTracking()
            .Where(currency => currency.IsSelectable || currency.Code == unitedStatesDollarCode)
            .OrderBy(currency => currency.SortOrder)
            .ThenBy(currency => currency.Code)
            .ToListAsync(cancellationToken);

        // Statement 2: the newest rate of each currency, the row with no newer row of the same currency. The primary key
        // (currency_identifier, rate_date) serves both the correlated check and the lookup.
        var currencyIdentifiers = currencies.Select(currency => currency.Identifier).ToList();
        var newestRates = await context.Set<ExchangeRate>()
            .AsNoTracking()
            .Where(rate => currencyIdentifiers.Contains(rate.CurrencyIdentifier))
            .Where(rate => !context.Set<ExchangeRate>().Any(newer =>
                newer.CurrencyIdentifier == rate.CurrencyIdentifier && newer.RateDate > rate.RateDate))
            .Select(rate => new ExchangeRatesQueryNewestRow(
                rate.CurrencyIdentifier,
                rate.UnitsPerUnitedStatesDollar,
                rate.RateDate.Year,
                rate.RateDate.Month,
                rate.RateDate.Day,
                rate.SourceName))
            .ToListAsync(cancellationToken);

        // The dollar is always present with rate 1 and today's date (UTC). Other currencies are left out without a rate.
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var result = new List<ExchangeRateReadModel>(currencies.Count);
        foreach (var currency in currencies)
        {
            if (currency.Code == unitedStatesDollarCode)
            {
                result.Add(new ExchangeRateReadModel(
                    currency.Code, currency.Name, currency.Symbol, currency.DecimalPlaces, 1m, today, BaseCurrencySourceName));
                continue;
            }

            var newest = newestRates.SingleOrDefault(rate => rate.CurrencyIdentifier == currency.Identifier);
            if (newest is not null)
            {
                result.Add(new ExchangeRateReadModel(
                    currency.Code,
                    currency.Name,
                    currency.Symbol,
                    currency.DecimalPlaces,
                    newest.UnitsPerUnitedStatesDollar,
                    new DateOnly(newest.RateYear, newest.RateMonth, newest.RateDay),
                    newest.SourceName));
            }
        }

        return new ExchangeRatesReadModel(result);
    }
}
