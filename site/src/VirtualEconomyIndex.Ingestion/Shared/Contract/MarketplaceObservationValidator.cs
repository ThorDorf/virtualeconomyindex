namespace VirtualEconomyIndex.Ingestion.Shared;

public static class MarketplaceObservationValidator
{
    private const int MaximumMarketHashNameLength = 255;
    private const int MinimumCurrencyCodeLength = 3;
    private const int MaximumCurrencyCodeLength = 10;
    private const decimal MaximumPrice = 10_000_000m;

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

        if (!IsValidPrice(observation.LowestPrice))
        {
            reason = "LowestPrice is negative or above the maximum.";
            return false;
        }

        if (!IsValidPrice(observation.MedianPrice))
        {
            reason = "MedianPrice is negative or above the maximum.";
            return false;
        }

        if (!IsValidPrice(observation.HighestBuyOrderPrice))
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

    private static bool IsValidPrice(decimal? price) => price is null or >= 0m and <= MaximumPrice;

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
