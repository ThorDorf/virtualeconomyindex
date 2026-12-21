using System.Globalization;
using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>What one response says about an item: null fields are unknown, and <see cref="IsMalformed"/> marks text that could not be read.</summary>
internal sealed record SteamCommunityMarketPrice(decimal? LowestPrice, decimal? MedianPrice, int? SalesCountLast24Hours, bool IsMalformed)
{
    public static readonly SteamCommunityMarketPrice None = new(null, null, null, IsMalformed: false);

    public static readonly SteamCommunityMarketPrice Malformed = new(null, null, null, IsMalformed: true);
}

/// <summary>Pure parser of one <c>market/priceoverview</c> response (data sources section 2.10).</summary>
internal static class SteamCommunityMarketResponseParser
{
    public const string CurrencyCode = "USD";

    private const char DollarSign = '$';

    /// <summary>
    /// A response without <c>success</c> or without <c>lowest_price</c> has no price. A price in any format other than
    /// dollar text makes the whole response malformed: a currency is never guessed.
    /// </summary>
    public static SteamCommunityMarketPrice Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        SteamCommunityMarketPriceOverview? overview;
        try
        {
            overview = JsonSerializer.Deserialize<SteamCommunityMarketPriceOverview>(json);
        }
        catch (JsonException)
        {
            return SteamCommunityMarketPrice.Malformed;
        }

        if (overview is not { Success: true })
        {
            return SteamCommunityMarketPrice.None;
        }

        if (!TryReadDollars(overview.LowestPrice, out decimal? lowestPrice)
            || !TryReadDollars(overview.MedianPrice, out decimal? medianPrice)
            || !TryReadCount(overview.Volume, out int? salesCount))
        {
            return SteamCommunityMarketPrice.Malformed;
        }

        return new SteamCommunityMarketPrice(lowestPrice, medianPrice, salesCount, IsMalformed: false);
    }

    /// <summary>Reads <c>$1,234.56</c>. An absent text is a null amount; anything else that is not positive dollar text fails.</summary>
    internal static bool TryReadDollars(string? text, out decimal? amount)
    {
        amount = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        // Steam sometimes names the currency after the amount; "$1.23 USD" says dollars twice.
        string trimmed = text.Trim();
        if (trimmed.EndsWith(CurrencyCode, StringComparison.Ordinal))
        {
            trimmed = trimmed[..^CurrencyCode.Length].TrimEnd();
        }

        if (trimmed.Length == 0
            || trimmed[0] != DollarSign
            || !decimal.TryParse(
                trimmed.AsSpan(1),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out decimal parsed)
            || parsed <= 0m)
        {
            return false;
        }

        amount = parsed;
        return true;
    }

    private static bool TryReadCount(string? text, out int? count)
    {
        count = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!int.TryParse(text.Trim(), NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out int parsed))
        {
            return false;
        }

        count = parsed;
        return true;
    }
}
