using System.Text;
using System.Text.Json;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.PublicData.ExchangeRates;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.ExchangeRates;

public sealed class ExchangeRatesJsonWriterTests
{
    private static ExchangeRateReadModel Rate(string code, decimal unitsPerDollar) =>
        new(code, code + " name", code, 2, unitsPerDollar, new DateOnly(2027, 1, 1), "EuropeanCentralBank");

    private static string Write(params ExchangeRateReadModel[] rates) =>
        Encoding.UTF8.GetString(ExchangeRatesJsonWriter.Write(new ExchangeRatesReadModel(rates)));

    [Fact]
    public void The_body_has_exactly_the_two_top_level_properties_base_and_rates()
    {
        using var document = JsonDocument.Parse(Write(Rate("EUR", 0.95m)));

        Assert.Equal(["base", "rates"], document.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal("USD", document.RootElement.GetProperty("base").GetString());
    }

    [Fact]
    public void Rates_are_written_as_plain_numbers_in_ordinal_order_of_code_without_the_dollar()
    {
        var json = Write(
            Rate("PLN", 4.1m),
            Rate("USD", 1m),
            Rate("EUR", 0.95m),
            Rate("CHF", 0.9m));

        Assert.Equal("""{"base":"USD","rates":{"CHF":0.9,"EUR":0.95,"PLN":4.1}}""", json);
    }

    [Fact]
    public void Rates_are_rounded_to_six_decimals_and_trailing_zeros_are_dropped()
    {
        var json = Write(
            Rate("EUR", 0.95000000m),
            Rate("JPY", 156.12345678m),
            Rate("SEK", 10.9999999m));

        Assert.Equal("""{"base":"USD","rates":{"EUR":0.95,"JPY":156.123457,"SEK":11}}""", json);
    }

    [Fact]
    public void A_model_without_rates_gives_an_empty_rates_object()
    {
        Assert.Equal("""{"base":"USD","rates":{}}""", Write());
    }

    [Fact]
    public void A_model_with_only_the_dollar_gives_an_empty_rates_object()
    {
        Assert.Equal("""{"base":"USD","rates":{}}""", Write(Rate("USD", 1m)));
    }
}
