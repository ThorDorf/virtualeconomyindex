namespace VirtualEconomyIndex.Ingestion.Shared;

public static class MarketplaceObservationValidator
{
    private const int MaximumMarketHashNameLength = 255;
    private const int MinimumCurrencyCodeLength = 3;
    private const int MaximumCurrencyCodeLength = 10;
    private const decimal MaximumPrice = 10_000_000m;

    /// <summary>One unit of a game currency is worth a tiny fraction of a cent, so its prices reach billions; the columns are <c>DECIMAL(18,4)</c>.</summary>
    private const decimal MaximumGameCurrencyPrice = 10_000_000_000_000m;

    /// <summary>International currency codes have 3 letters; the code of a game currency always has more (<c>currencies.code</c>).</summary>
    private const int InternationalCurrencyCodeLength = 3;

    public static bool IsValid(MarketplaceObservation observation, out string reason)
    {
        ArgumentNullException.ThrowIfNull(observation);

        if (string.IsNullOrEmpty(observation.MarketHashName))
        {
            reason = "MarketHashName is empty.";
            return false;
        }

        if (observation.MarketHashName.Length > MaximumMarketHashNameLength)
        {
            reason = $"MarketHashName is longer than {MaximumMarketHashNameLength} characters.";
            return false;
        }

        if (!IsValidCurrencyCode(observation.CurrencyCode))
        {
            reason = $"CurrencyCode must be {MinimumCurrencyCodeLength} to {MaximumCurrencyCodeLength} upper-case letters.";
            return false;
        }

        decimal maximumPrice = observation.CurrencyCode.Length > InternationalCurrencyCodeLength ? MaximumGameCurrencyPrice : MaximumPrice;
        if (!IsValidPrice(observation.LowestPrice, maximumPrice))
        {
            reason = "LowestPrice is negative or above the maximum.";
            return false;
        }

        if (!IsValidPrice(observation.MedianPrice, maximumPrice))
        {
            reason = "MedianPrice is negative or above the maximum.";
            return false;
        }

        if (!IsValidPrice(observation.HighestBuyOrderPrice, maximumPrice))
        {
            reason = "HighestBuyOrderPrice is negative or above the maximum.";
            return false;
        }

        if (observation.Quantity < 0)
        {
            reason = "Quantity is negative.";
            return false;
        }

        if (observation.SalesCountLast24Hours < 0)
        {
            reason = "SalesCountLast24Hours is negative.";
            return false;
        }

        if (observation.ObservedAtUtc.Kind != DateTimeKind.Utc)
        {
            reason = "ObservedAtUtc is not in Coordinated Universal Time.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private static bool IsValidPrice(decimal? price, decimal maximumPrice) => price is null || (price >= 0m && price <= maximumPrice);

    private static bool IsValidCurrencyCode(string? currencyCode)
    {
        if (currencyCode is null
            || currencyCode.Length < MinimumCurrencyCodeLength
            || currencyCode.Length > MaximumCurrencyCodeLength)
        {
            return false;
        }

        foreach (char character in currencyCode)
        {
            if (character is < 'A' or > 'Z')
            {
                return false;
            }
        }

        return true;
    }
}
