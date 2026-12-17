using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Contract;

public sealed class MarketplaceObservationValidatorTests
{
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static MarketplaceObservation Valid() => new(
        "AK-47 | Redline (Field-Tested)", "123", 10.5m, "USD", 4, 11m, 9m, 7, "https://example.com/item", ObservedAtUtc, null);

    [Fact]
    public void Accepts_a_valid_observation()
    {
        Assert.True(MarketplaceObservationValidator.IsValid(Valid(), out string reason));
        Assert.Equal(string.Empty, reason);
    }

    [Fact]
    public void Accepts_missing_optional_values_and_boundary_values()
    {
        MarketplaceObservation observation = Valid() with
        {
            LowestPrice = 10_000_000m,
            MedianPrice = null,
            HighestBuyOrderPrice = 0m,
            Quantity = 0,
            SalesCountLast24Hours = null,
            MarketHashName = new string('a', 255),
            CurrencyCode = "ABCDEFGHIJ",
        };

        Assert.True(MarketplaceObservationValidator.IsValid(observation, out _));
    }

    [Fact]
    public void Rejects_an_empty_market_hash_name()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { MarketHashName = string.Empty }, out string reason));
        Assert.Contains("MarketHashName", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_market_hash_name_longer_than_255_characters()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { MarketHashName = new string('a', 256) }, out string reason));
        Assert.Contains("MarketHashName", reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("US")]
    [InlineData("usd")]
    [InlineData("US1")]
    [InlineData("ABCDEFGHIJK")]
    [InlineData("")]
    public void Rejects_an_invalid_currency_code(string currencyCode)
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { CurrencyCode = currencyCode }, out string reason));
        Assert.Contains("CurrencyCode", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_negative_lowest_price()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { LowestPrice = -0.01m }, out string reason));
        Assert.Contains("LowestPrice", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_lowest_price_above_the_maximum()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { LowestPrice = 10_000_000.01m }, out string reason));
        Assert.Contains("LowestPrice", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_negative_median_price()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { MedianPrice = -1m }, out string reason));
        Assert.Contains("MedianPrice", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_median_price_above_the_maximum()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { MedianPrice = 10_000_001m }, out string reason));
        Assert.Contains("MedianPrice", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_negative_highest_buy_order_price()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { HighestBuyOrderPrice = -1m }, out string reason));
        Assert.Contains("HighestBuyOrderPrice", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_highest_buy_order_price_above_the_maximum()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { HighestBuyOrderPrice = 10_000_001m }, out string reason));
        Assert.Contains("HighestBuyOrderPrice", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_negative_quantity()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { Quantity = -1 }, out string reason));
        Assert.Contains("Quantity", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_negative_sales_count()
    {
        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { SalesCountLast24Hours = -1 }, out string reason));
        Assert.Contains("SalesCountLast24Hours", reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Rejects_an_observation_time_that_is_not_utc(DateTimeKind kind)
    {
        DateTime observedAt = DateTime.SpecifyKind(ObservedAtUtc, kind);

        Assert.False(MarketplaceObservationValidator.IsValid(Valid() with { ObservedAtUtc = observedAt }, out string reason));
        Assert.Contains("ObservedAtUtc", reason, StringComparison.Ordinal);
    }
}
