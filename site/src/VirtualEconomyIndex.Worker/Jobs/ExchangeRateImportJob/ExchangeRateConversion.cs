using VirtualEconomyIndex.Ingestion.ExchangeRates;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

/// <summary>
/// Turns euro-based reference rates into dollar-based rates (data model section 2.2: the import job divides by the dollar rate).
/// </summary>
public static class ExchangeRateConversion
{
    public const string UnitedStatesDollarCode = "USD";

    /// <summary>The scale of <c>exchange_rates.units_per_united_states_dollar</c>, <c>DECIMAL(18,8)</c>.</summary>
    public const int StoredScale = 8;

    /// <summary>
    /// Returns, for each date that has a positive dollar rate, the units of every currency per one dollar:
    /// the euro rate of the currency divided by the euro rate of the dollar. The dollar itself is 1. A date without a
    /// dollar rate is left out, and so is a rate that is not positive.
    /// </summary>
    public static IReadOnlyList<DollarBasedRate> ToDollarBased(IEnumerable<EuroReferenceRate> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        var converted = new List<DollarBasedRate>();
        foreach (var dateGroup in rates.GroupBy(rate => rate.RateDate).OrderBy(group => group.Key))
        {
            var dollarRate = dateGroup
                .Where(rate => string.Equals(rate.CurrencyCode, UnitedStatesDollarCode, StringComparison.OrdinalIgnoreCase))
                .Select(rate => rate.UnitsPerEuro)
                .FirstOrDefault();
            if (dollarRate <= 0m)
            {
                continue;
            }

            foreach (var rate in dateGroup.Where(rate => rate.UnitsPerEuro > 0m))
            {
                var isDollar = string.Equals(rate.CurrencyCode, UnitedStatesDollarCode, StringComparison.OrdinalIgnoreCase);
                var unitsPerDollar = isDollar
                    ? 1m
                    : Math.Round(rate.UnitsPerEuro / dollarRate, StoredScale, MidpointRounding.AwayFromZero);
                converted.Add(new DollarBasedRate(rate.RateDate, rate.CurrencyCode.ToUpperInvariant(), unitsPerDollar));
            }
        }

        return converted;
    }
}

/// <summary>Units of <paramref name="CurrencyCode"/> for one United States dollar on <paramref name="RateDate"/>.</summary>
public sealed record DollarBasedRate(DateOnly RateDate, string CurrencyCode, decimal UnitsPerUnitedStatesDollar);
