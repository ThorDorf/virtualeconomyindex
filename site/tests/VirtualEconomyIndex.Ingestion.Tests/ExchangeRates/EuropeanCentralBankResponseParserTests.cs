using System.Globalization;
using System.Text;
using System.Xml;
using VirtualEconomyIndex.Ingestion.ExchangeRates;

namespace VirtualEconomyIndex.Ingestion.Tests.ExchangeRates;

public sealed class EuropeanCentralBankResponseParserTests
{
    private static readonly DateOnly DailyDate = new(2026, 12, 17);

    [Fact]
    [Trait("Category", "Unit")]
    public async Task DailyFileParsesEveryCurrencyAndAddsTheEuroWithRateOne()
    {
        EuropeanCentralBankParseResult result = await ParseFileAsync(ExchangeRateTestContext.DailyFixturePath);

        Assert.Equal(0, result.SkippedRowCount);
        Assert.Equal(6, result.Rates.Count);
        Assert.Contains(result.Rates, rate => rate.CurrencyCode == "EUR" && rate.UnitsPerEuro == 1m && rate.RateDate == DailyDate);
        Assert.Contains(result.Rates, rate => rate.CurrencyCode == "USD" && rate.UnitsPerEuro == 1.0711m && rate.RateDate == DailyDate);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task RatesArePinnedAsUnitsPerEuroAndNotConverted()
    {
        // The unit pin: 1.0711 is US dollars per euro; the parser never divides or converts it.
        EuropeanCentralBankParseResult result = await ParseFileAsync(ExchangeRateTestContext.DailyFixturePath);

        EuroReferenceRate dollar = Assert.Single(result.Rates, rate => rate.CurrencyCode == "USD");
        Assert.Equal(1.0711m, dollar.UnitsPerEuro);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task NinetyDayFileParsesFiveDatesWithEuroOnEachDate()
    {
        EuropeanCentralBankParseResult result = await ParseFileAsync(ExchangeRateTestContext.NinetyDaysFixturePath);

        Assert.Equal(0, result.SkippedRowCount);
        Assert.Equal(5, result.Rates.Select(rate => rate.RateDate).Distinct().Count());
        Assert.Equal(5, result.Rates.Count(rate => rate.CurrencyCode == "EUR" && rate.UnitsPerEuro == 1m));
        Assert.Contains(result.Rates, rate => rate.RateDate == new DateOnly(2026, 12, 11) && rate.CurrencyCode == "USD");
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task MalformedRateRowIsSkippedAndCounted()
    {
        const string document = """
            <?xml version="1.0" encoding="UTF-8"?>
            <gesmes:Envelope xmlns:gesmes="http://www.gesmes.org/xml/2002-08-01" xmlns="http://www.ecb.int/vocabulary/2002-08-01/eurofxref">
            <Cube><Cube time="2026-12-17">
            <Cube currency="USD" rate="1.0711"/>
            <Cube currency="GBP" rate="not-a-number"/>
            <Cube currency="CHF" rate="-1"/>
            <Cube currency="us" rate="1.0"/>
            </Cube></Cube>
            </gesmes:Envelope>
            """;

        EuropeanCentralBankParseResult result = await ParseTextAsync(document);

        Assert.Equal(3, result.SkippedRowCount);
        Assert.Equal(["EUR", "USD"], result.Rates.Select(rate => rate.CurrencyCode).Order(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task RateIsParsedWithTheInvariantCultureNotTheCurrentCulture()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            EuropeanCentralBankParseResult result = await ParseFileAsync(ExchangeRateTestContext.DailyFixturePath);

            Assert.Equal(0.8650m, result.Rates.Single(rate => rate.CurrencyCode == "GBP").UnitsPerEuro);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task DocumentWithADocumentTypeDeclarationIsRejected()
    {
        const string document = """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE foo [<!ENTITY bar SYSTEM "file:///etc/passwd">]>
            <gesmes:Envelope xmlns:gesmes="http://www.gesmes.org/xml/2002-08-01"><Cube><Cube time="2026-12-17"><Cube currency="USD" rate="&bar;"/></Cube></Cube></gesmes:Envelope>
            """;

        await Assert.ThrowsAsync<XmlException>(() => ParseTextAsync(document));
    }

    private static async Task<EuropeanCentralBankParseResult> ParseFileAsync(string path)
    {
        await using FileStream stream = File.OpenRead(path);
        return await EuropeanCentralBankResponseParser.ParseAsync(stream, CancellationToken.None);
    }

    private static async Task<EuropeanCentralBankParseResult> ParseTextAsync(string text)
    {
        await using MemoryStream stream = new(Encoding.UTF8.GetBytes(text));
        return await EuropeanCentralBankResponseParser.ParseAsync(stream, CancellationToken.None);
    }
}
