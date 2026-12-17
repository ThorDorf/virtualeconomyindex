namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>A price with its source marketplace and the time it was observed (DATA-3).</summary>
public sealed record Price
{
    public Price(Money amount, string marketplaceConnectorName, DateTime observedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marketplaceConnectorName);

        if (amount.MinorUnits < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "A price cannot be negative.");
        }

        if (observedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The observation time must have kind Utc.", nameof(observedAtUtc));
        }

        Amount = amount;
        MarketplaceConnectorName = marketplaceConnectorName;
        ObservedAtUtc = observedAtUtc;
    }

    public Money Amount { get; }

    public string MarketplaceConnectorName { get; }

    public DateTime ObservedAtUtc { get; }
}
