using System.Buffers;
using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.MarketCsgo;

/// <summary>
/// Reads the Market.CSGO price file, <c>{ "success", "time", "currency", "items": [ ... ] }</c>, into normalised
/// observations. Pure: a stream in, observations and a skipped-row count out. No database, no network, no currency
/// conversion. The <c>items</c> array is read element by element, not loaded whole.
/// </summary>
internal static class MarketCsgoResponseParser
{
    private const int InitialBufferSize = 16 * 1024;

    /// <summary>
    /// Used only when the file carries no top-level <c>currency</c>: the connector requests the dollar file
    /// (data sources section 2.8), so dollars are what the prices are.
    /// </summary>
    private const string DefaultCurrencyCode = "USD";

    /// <exception cref="HttpRequestException">The file says <c>success</c> is false, or carries no <c>success</c> flag, or is not a JSON object.</exception>
    public static async Task<MarketCsgoParseResult> ParseAsync(Stream responseStream, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);

        List<MarketCsgoPriceRow> rows = [];
        int skippedRowCount = 0;
        bool? success = null;
        string? currencyCode = null;

        byte[] buffer = ArrayPool<byte>.Shared.Rent(InitialBufferSize);
        try
        {
            int bufferedLength = 0;
            bool isFinalBlock = false;
            JsonReaderState state = default;
            string? currentProperty = null;
            bool insideItems = false;

            while (!isFinalBlock)
            {
                if (bufferedLength == buffer.Length)
                {
                    byte[] larger = ArrayPool<byte>.Shared.Rent(buffer.Length * 2);
                    Buffer.BlockCopy(buffer, 0, larger, 0, bufferedLength);
                    ArrayPool<byte>.Shared.Return(buffer);
                    buffer = larger;
                }

                int read = await responseStream
                    .ReadAsync(buffer.AsMemory(bufferedLength), cancellationToken)
                    .ConfigureAwait(false);
                bufferedLength += read;
                isFinalBlock = read == 0;

                int consumed = Consume(
                    buffer.AsSpan(0, bufferedLength),
                    isFinalBlock,
                    ref state,
                    ref currentProperty,
                    ref insideItems,
                    ref success,
                    ref currencyCode,
                    rows,
                    ref skippedRowCount);

                Buffer.BlockCopy(buffer, consumed, buffer, 0, bufferedLength - consumed);
                bufferedLength -= consumed;
            }
        }
        catch (JsonException exception)
        {
            throw new HttpRequestException("The Market.CSGO price file is not valid JSON.", exception);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        if (success != true)
        {
            throw new HttpRequestException("The Market.CSGO price file does not report success.");
        }

        string currency = string.IsNullOrWhiteSpace(currencyCode) ? DefaultCurrencyCode : currencyCode;
        return Merge(rows, currency, observedAtUtc, skippedRowCount);
    }

    /// <summary>
    /// Walks as many tokens as the buffered bytes allow and returns the number of bytes consumed. A value whose bytes are
    /// not all buffered yet is left unconsumed, so the caller reads more and calls again.
    /// </summary>
    private static int Consume(
        ReadOnlySpan<byte> bytes,
        bool isFinalBlock,
        ref JsonReaderState state,
        ref string? currentProperty,
        ref bool insideItems,
        ref bool? success,
        ref string? currencyCode,
        List<MarketCsgoPriceRow> rows,
        ref int skippedRowCount)
    {
        Utf8JsonReader reader = new(bytes, isFinalBlock, state);

        while (true)
        {
            Utf8JsonReader beforeToken = reader;
            if (!reader.Read())
            {
                state = beforeToken.CurrentState;
                return (int)beforeToken.BytesConsumed;
            }

            int depth = reader.CurrentDepth;
            JsonTokenType tokenType = reader.TokenType;

            if (depth == 0)
            {
                if (tokenType != JsonTokenType.StartObject && tokenType != JsonTokenType.EndObject)
                {
                    throw new JsonException("The top level of the price file is not an object.");
                }

                continue;
            }

            if (insideItems && depth == 2)
            {
                // One element of "items".
                if (tokenType == JsonTokenType.StartObject)
                {
                    Utf8JsonReader probe = reader;
                    if (!probe.TrySkip())
                    {
                        state = beforeToken.CurrentState;
                        return (int)beforeToken.BytesConsumed;
                    }

                    using JsonDocument document = JsonDocument.ParseValue(ref reader);
                    if (TryReadRow(document.RootElement, out MarketCsgoPriceRow? row))
                    {
                        rows.Add(row!);
                    }
                    else
                    {
                        skippedRowCount++;
                    }
                }
                else
                {
                    if (tokenType == JsonTokenType.StartArray && !TrySkipValue(ref reader))
                    {
                        state = beforeToken.CurrentState;
                        return (int)beforeToken.BytesConsumed;
                    }

                    skippedRowCount++;
                }

                continue;
            }

            if (depth != 1)
            {
                continue;
            }

            switch (tokenType)
            {
                case JsonTokenType.PropertyName:
                    currentProperty = reader.GetString();
                    break;
                case JsonTokenType.StartArray when currentProperty == "items":
                    insideItems = true;
                    break;
                case JsonTokenType.EndArray when insideItems:
                    insideItems = false;
                    break;
                case JsonTokenType.StartObject or JsonTokenType.StartArray:
                    if (!TrySkipValue(ref reader))
                    {
                        state = beforeToken.CurrentState;
                        return (int)beforeToken.BytesConsumed;
                    }

                    break;
                case JsonTokenType.True or JsonTokenType.False when currentProperty == "success":
                    success = tokenType == JsonTokenType.True;
                    break;
                case JsonTokenType.String when currentProperty == "currency":
                    currencyCode = reader.GetString();
                    break;
                default:
                    break;
            }
        }
    }

    private static bool TrySkipValue(ref Utf8JsonReader reader) => reader.TrySkip();

    /// <summary>
    /// Reads one element. A row without a usable <c>market_hash_name</c>, or with a price or volume that is neither a
    /// number nor a numeric string, is malformed. A null or absent price or volume is valid and stays null.
    /// </summary>
    internal static bool TryReadRow(JsonElement element, out MarketCsgoPriceRow? row)
    {
        row = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("market_hash_name", out JsonElement nameElement)
            || nameElement.ValueKind != JsonValueKind.String
            || string.IsNullOrEmpty(nameElement.GetString()))
        {
            return false;
        }

        if (!TryReadDecimal(element, "price", out decimal? price)
            || !TryReadInteger(element, "volume", out int? volume))
        {
            return false;
        }

        row = new MarketCsgoPriceRow(nameElement.GetString()!, price, volume);
        return true;
    }

    /// <summary>The price is believed to be a decimal string in major units; a JSON number is accepted too. Parsed with the invariant culture.</summary>
    private static bool TryReadDecimal(JsonElement element, string propertyName, out decimal? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out JsonElement property) || property.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        switch (property.ValueKind)
        {
            case JsonValueKind.Number when property.TryGetDecimal(out decimal number):
                value = number;
                return true;
            case JsonValueKind.String
                when decimal.TryParse(property.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed):
                value = parsed;
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadInteger(JsonElement element, string propertyName, out int? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out JsonElement property) || property.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        switch (property.ValueKind)
        {
            case JsonValueKind.Number when property.TryGetInt32(out int number):
                value = number;
                return true;
            case JsonValueKind.String
                when int.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed):
                value = parsed;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Several rows for one name become one observation: the lowest non-null price and the sum of the non-null
    /// volumes (null when every volume is null), as connector procedure C6 requires.
    /// </summary>
    private static MarketCsgoParseResult Merge(List<MarketCsgoPriceRow> rows, string currencyCode, DateTime observedAtUtc, int skippedRowCount)
    {
        Dictionary<string, (decimal? Price, int? Quantity)> byName = new(StringComparer.Ordinal);
        List<string> namesInOrder = [];

        foreach (MarketCsgoPriceRow row in rows)
        {
            if (!byName.TryGetValue(row.MarketHashName, out (decimal? Price, int? Quantity) current))
            {
                byName.Add(row.MarketHashName, (row.Price, row.Volume));
                namesInOrder.Add(row.MarketHashName);
                continue;
            }

            decimal? price = (current.Price, row.Price) switch
            {
                (null, var other) => other,
                (var existing, null) => existing,
                (var existing, var other) => Math.Min(existing!.Value, other!.Value),
            };
            int? quantity = (current.Quantity, row.Volume) switch
            {
                (null, var other) => other,
                (var existing, null) => existing,
                (var existing, var other) => existing + other,
            };
            byName[row.MarketHashName] = (price, quantity);
        }

        List<MarketplaceObservation> observations = [];
        foreach (string name in namesInOrder)
        {
            (decimal? price, int? quantity) = byName[name];

            // The meaning of "volume" is not documented where it can be read without JavaScript (see the README), so it is
            // mapped to Quantity as data sources section 2.8 says and SalesCountLast24Hours stays null.
            MarketplaceObservation observation = new(
                MarketHashName: name,
                ExternalItemIdentifier: null,
                LowestPrice: price,
                CurrencyCode: currencyCode,
                Quantity: quantity,
                MedianPrice: null,
                HighestBuyOrderPrice: null,
                SalesCountLast24Hours: null,
                ListingUrl: null,
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: null);

            if (MarketplaceObservationValidator.IsValid(observation, out _))
            {
                observations.Add(observation);
            }
            else
            {
                skippedRowCount++;
            }
        }

        return new MarketCsgoParseResult(observations, skippedRowCount);
    }
}

/// <summary>The observations of one response and the number of rows that were skipped as malformed or invalid.</summary>
internal sealed record MarketCsgoParseResult(IReadOnlyList<MarketplaceObservation> Observations, int SkippedRowCount);
