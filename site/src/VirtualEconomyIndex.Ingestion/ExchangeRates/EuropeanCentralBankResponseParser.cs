using System.Globalization;
using System.Xml;

namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>
/// Reads an <c>eurofxref</c> XML file: a <c>Cube</c> with <c>time</c> per date, containing <c>Cube</c> elements with
/// <c>currency</c> and <c>rate</c>. Pure: no network, no database, no currency conversion. Document type declarations are
/// rejected, so the parser never resolves external entities. A malformed rate row is skipped and counted (procedure C6).
/// </summary>
public static class EuropeanCentralBankResponseParser
{
    private const string EuroCurrencyCode = "EUR";
    private const string DateFormat = "yyyy-MM-dd";
    private const string CubeElementName = "Cube";

    /// <exception cref="System.Xml.XmlException">The document is not well formed or contains a document type declaration.</exception>
    public static async Task<EuropeanCentralBankParseResult> ParseAsync(Stream responseStream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);

        XmlReaderSettings settings = new()
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        };

        List<EuroReferenceRate> rates = [];
        int skippedRowCount = 0;
        DateOnly? currentDate = null;

        using XmlReader reader = XmlReader.Create(responseStream, settings);
        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != CubeElementName)
            {
                continue;
            }

            string? time = reader.GetAttribute("time");
            if (time is not null)
            {
                currentDate = DateOnly.TryParseExact(time, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedDate)
                    ? parsedDate
                    : null;
                if (currentDate is null)
                {
                    skippedRowCount++;
                }
                else
                {
                    rates.Add(new EuroReferenceRate(currentDate.Value, EuroCurrencyCode, 1m));
                }

                continue;
            }

            string? currency = reader.GetAttribute("currency");
            if (currency is null)
            {
                continue;
            }

            if (currentDate is null
                || !IsCurrencyCode(currency)
                || !decimal.TryParse(reader.GetAttribute("rate"), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal unitsPerEuro)
                || unitsPerEuro <= 0)
            {
                skippedRowCount++;
                continue;
            }

            rates.Add(new EuroReferenceRate(currentDate.Value, currency, unitsPerEuro));
        }

        return new EuropeanCentralBankParseResult(rates, skippedRowCount);
    }

    private static bool IsCurrencyCode(string value) =>
        value.Length == 3
        && value != EuroCurrencyCode
        && value.All(character => character is >= 'A' and <= 'Z');
}
