using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Features.PublicData.ExchangeRates;

/// <summary>
/// Writes <c>{ "base": "USD", "rates": { "EUR": 0.95 } }</c>: one property per currency of the read model except the
/// dollar, in ordinal order of code, each rate rounded to at most six decimals (DATA-7, URL-3).
/// </summary>
public static class ExchangeRatesJsonWriter
{
    /// <summary>The number of decimal places a rate is written with at most.</summary>
    public const int MaximumDecimalPlaces = 6;

    public static readonly string BaseCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public static byte[] Write(ExchangeRatesReadModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("base", BaseCurrencyCode);
            writer.WriteStartObject("rates");
            foreach (var rate in model.Rates
                .Where(rate => rate.CurrencyCode != BaseCurrencyCode)
                .OrderBy(rate => rate.CurrencyCode, StringComparer.Ordinal))
            {
                var rounded = decimal.Round(rate.UnitsPerUnitedStatesDollar, MaximumDecimalPlaces, MidpointRounding.ToEven);
                writer.WriteNumber(rate.CurrencyCode, StripTrailingZeros(rounded));
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Removes trailing zeros from the decimal's scale (<c>0.950000</c> becomes <c>0.95</c>). <c>decimal</c> has no
    /// <c>Normalize</c> method, and its scale survives arithmetic, so the value is formatted with at most six decimals and
    /// parsed again.
    /// </summary>
    private static decimal StripTrailingZeros(decimal value) =>
        decimal.Parse(value.ToString("0.######", CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture);
}
