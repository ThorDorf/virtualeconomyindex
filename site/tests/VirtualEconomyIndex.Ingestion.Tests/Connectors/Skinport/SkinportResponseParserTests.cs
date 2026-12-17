using System.Text;
using VirtualEconomyIndex.Ingestion.Connectors.Skinport;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Skinport;

public sealed class SkinportResponseParserTests
{
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task EmptyArrayGivesNoObservationsAndNoSkippedRows()
    {
        SkinportParseResult result = await ParseAsync("[]");

        Assert.Empty(result.Observations);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndCounted()
    {
        const string json = """
            [
              "not an object",
              { "market_hash_name": 5, "currency": "USD", "quantity": 1, "min_price": 1 },
              { "market_hash_name": "Valid Item", "currency": "USD", "quantity": 1, "min_price": 2.5 },
              { "market_hash_name": "", "currency": "USD", "quantity": 1, "min_price": 2.5 },
              { "market_hash_name": "No Currency", "quantity": 1, "min_price": 2.5 }
            ]
            """;

        SkinportParseResult result = await ParseAsync(json);

        Assert.Equal(4, result.SkippedRowCount);
        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Equal("Valid Item", observation.MarketHashName);
    }

    [Fact]
    public async Task NegativePriceIsRejectedByTheObservationValidator()
    {
        const string json = """[ { "market_hash_name": "Negative", "currency": "USD", "quantity": 1, "min_price": -1 } ]""";

        SkinportParseResult result = await ParseAsync(json);

        Assert.Empty(result.Observations);
        Assert.Equal(1, result.SkippedRowCount);
    }

    [Fact]
    public async Task CurrencyOtherThanDollarsIsPassedThroughWithoutConversion()
    {
        const string json = """[ { "market_hash_name": "Euro Item", "currency": "EUR", "quantity": 2, "min_price": 22 } ]""";

        SkinportParseResult result = await ParseAsync(json);

        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Equal("EUR", observation.CurrencyCode);
        Assert.Equal(22m, observation.LowestPrice);
    }

    [Fact]
    public async Task ObservationTimeIsTheTimeGivenByTheCaller()
    {
        SkinportParseResult result = await ParseAsync("""[ { "market_hash_name": "Item", "currency": "USD", "quantity": 1, "min_price": 1 } ]""");

        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Equal(ObservedAtUtc, observation.ObservedAtUtc);
        Assert.Equal(DateTimeKind.Utc, observation.ObservedAtUtc.Kind);
    }

    [Fact]
    public async Task ObservedAtLocalTimeIsRejected()
    {
        DateTime localTime = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Local);

        await Assert.ThrowsAsync<ArgumentException>(() => SkinportResponseParser.ParseAsync(
            new MemoryStream(Encoding.UTF8.GetBytes("[]")),
            localTime,
            CancellationToken.None));
    }

    private static Task<SkinportParseResult> ParseAsync(string json)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return SkinportResponseParser.ParseAsync(stream, ObservedAtUtc, CancellationToken.None);
    }
}
